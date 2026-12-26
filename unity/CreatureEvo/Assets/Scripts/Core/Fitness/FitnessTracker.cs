using System;
using Evo.Core.Genomes;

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
        private int _torsoSteps;
        private double _slip;
        // Per leg. armed: the foot has been on the ground, so its next landing ends a full step.
        private readonly int[] _footSteps = new int[QuadrupedTemplate.LegCount];
        private readonly bool[] _armed = new bool[QuadrupedTemplate.LegCount];
        private readonly bool[] _unsupported = new bool[QuadrupedTemplate.LegCount];
        private readonly float[] _peak = new float[QuadrupedTemplate.LegCount];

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
        // slipSpeed: sum of the horizontal speeds of the grounded parts, m/s.
        // heights: height of each part's lowest point, indexed by part id; null when not measured.
        public void Step(double x, double z, double tilt, bool airborne, double slipSpeed = 0, float[] heights = null)
        {
            if (Done)
                return;
            _steps++;
            if (!double.IsFinite(x) || !double.IsFinite(z) || !double.IsFinite(tilt) || !double.IsFinite(slipSpeed))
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
                for (int leg = 0; heights != null && leg < QuadrupedTemplate.LegCount; leg++)
                    _armed[leg] = Grounded(heights, QuadrupedTemplate.LowerPart(leg));
                return;
            }

            _dx = x - _startX;
            _dz = z - _startZ;
            bool fallen = tilt > _settings.FallenAngle;
            if (fallen)
                _fallenSteps++;
            if (airborne)
                _airborneSteps++;
            _slip += slipSpeed * _stepSeconds;
            bool torsoDown = heights != null && Grounded(heights, 0);
            if (torsoDown)
                _torsoSteps++;
            if (heights != null)
                CountFootSteps(heights);

            if (_settings.EarlyStop && _steps == _earlyStopStep && _dx < _settings.EarlyStopDistance)
            {
                _stoppedEarly = true;
                int remaining = _totalSteps - _earlyStopStep;
                if (fallen)
                    _fallenSteps += remaining;
                if (airborne)
                    _airborneSteps += remaining;
                if (torsoDown)
                    _torsoSteps += remaining;
                // Otherwise a stopped individual would pay for only the slip before the stop.
                _slip *= (double)(_totalSteps - _warmupStep) / (_earlyStopStep - _warmupStep);
            }
        }

        private static bool Grounded(float[] heights, int part) => heights[part] < QuadrupedTemplate.GroundedHeight;

        private void CountFootSteps(float[] heights)
        {
            int grounded = 0;
            for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
                if (Grounded(heights, QuadrupedTemplate.LowerPart(leg)))
                    grounded++;

            for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
            {
                int part = QuadrupedTemplate.LowerPart(leg);
                if (Grounded(heights, part))
                {
                    if (_armed[leg] && !_unsupported[leg] && _peak[leg] >= QuadrupedTemplate.StepHeight)
                        _footSteps[leg]++;
                    _armed[leg] = true;
                    _unsupported[leg] = false;
                    _peak[leg] = 0;
                }
                else
                {
                    _peak[leg] = Math.Max(_peak[leg], heights[part]);
                    // This foot is in the air, so any grounded foot is another one.
                    if (grounded == 0)
                        _unsupported[leg] = true;
                }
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
                TorsoSeconds = _torsoSteps * _stepSeconds,
                Slip = _slip,
                FootSteps = (int[])_footSteps.Clone(),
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
