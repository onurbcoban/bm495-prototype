using System;

namespace Evo.Core.Fitness
{
    public sealed class FitnessTracker
    {
        // A float step size such as 0.02f gives 100.000002 steps for 2 s; without the slack that rounds up to 101.
        private const double StepTolerance = 0.001;

        private readonly FitnessSettings _settings;
        private readonly double _stepSeconds;
        private readonly int _totalSteps, _warmupStep, _earlyStopStep;
        private double _startX, _startZ, _dx, _dz;
        private int _steps, _fallenSteps, _airborneSteps;
        private bool _invalid, _stoppedEarly;

        public FitnessTracker(FitnessSettings settings, double stepSeconds)
        {
            _settings = settings;
            _stepSeconds = stepSeconds;
            _totalSteps = (int)StepCount(settings.Duration, stepSeconds);
            _warmupStep = (int)StepCount(settings.Warmup, stepSeconds);
            _earlyStopStep = (int)StepCount(settings.EarlyStopTime, stepSeconds);
        }

        public bool Done => _invalid || _stoppedEarly || _steps >= _totalSteps;

        // Call once after each physics step. tilt: radians from vertical.
        public void Step(double x, double z, double tilt, bool airborne)
        {
            if (Done)
                return;
            _steps++;
            if (!double.IsFinite(x) || !double.IsFinite(z) || !double.IsFinite(tilt))
            {
                _invalid = true;
                return;
            }

            if (_steps < _warmupStep)
                return;
            if (_steps == _warmupStep)
            {
                _startX = x;
                _startZ = z;
                return;
            }

            _dx = x - _startX;
            _dz = z - _startZ;
            bool fallen = tilt > _settings.FallenAngle;
            if (fallen)
                _fallenSteps++;
            if (airborne)
                _airborneSteps++;

            if (_settings.EarlyStop && _steps == _earlyStopStep && _dx < _settings.EarlyStopDistance)
            {
                _stoppedEarly = true;
                int remaining = _totalSteps - _earlyStopStep;
                if (fallen)
                    _fallenSteps += remaining;
                if (airborne)
                    _airborneSteps += remaining;
            }
        }

        public void MarkInvalid() => _invalid = true;

        public Measurement Finish()
        {
            if (!Done)
                throw new InvalidOperationException("Measurement is not finished.");

            double horizontal = Math.Sqrt(_dx * _dx + _dz * _dz);
            bool invalid = _invalid || !float.IsFinite((float)_dx) || !float.IsFinite((float)horizontal);
            return new Measurement
            {
                Dx = invalid ? 0 : _dx,
                Horizontal = invalid ? 0 : horizontal,
                FallenSeconds = _fallenSteps * _stepSeconds,
                AirborneSeconds = _airborneSteps * _stepSeconds,
                Steps = _steps,
                Invalid = invalid,
                StoppedEarly = _stoppedEarly
            };
        }

        // A double, so that a count too large for an int can still be compared.
        internal static double StepCount(double seconds, double stepSeconds) =>
            Math.Ceiling(seconds / stepSeconds - StepTolerance);
    }
}
