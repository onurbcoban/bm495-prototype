using Evo.Core.Config;
using Evo.Core.Genomes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evo.Sim
{
    public static class CreatureBuilder
    {
        public const int CreatureLayer = 8;

        // origin: the ground point under the torso centre. scene: the active scene when not given.
        public static Creature Build(Genome genome, SimSettings settings, Vector3 origin, Scene scene = default)
        {
            // Inactive until complete, so the joint tree is built once.
            var root = new GameObject("Creature");
            root.SetActive(false);
            try
            {
                // Before any body is added, so that it joins that scene's physics.
                if (scene != default)
                    SceneManager.MoveGameObjectToScene(root, scene);
                return Assemble(root, genome, settings, origin);
            }
            catch
            {
                // The caller never receives the half-built creature, so nobody else could remove it.
                Object.DestroyImmediate(root);
                throw;
            }
        }

        private static Creature Assemble(GameObject root, Genome genome, SimSettings settings, Vector3 origin)
        {
            var parts = new ArticulationBody[genome.Parts.Count];
            PartGene torso = genome.Parts[0];

            root.transform.position = origin + Vector3.up
                * (QuadrupedTemplate.SpawnClearance + LongestLeg(genome) + torso.SizeY / 2f);
            parts[0] = AddBody(root, torso);

            // Parents come before their children in id order.
            for (int i = 1; i < parts.Length; i++)
            {
                PartGene gene = genome.Parts[i];
                PartGene parent = genome.Parts[gene.Parent];

                var child = new GameObject($"Part{i}");
                child.transform.SetParent(parts[gene.Parent].transform, false);
                child.transform.localPosition = new Vector3(
                    gene.AnchorU * parent.SizeX,
                    -(parent.SizeY + gene.SizeY) / 2f,
                    gene.AnchorV * parent.SizeZ);
                parts[i] = AddBody(child, gene);
                AddJoint(parts[i], gene, settings);
            }

            root.SetActive(true);
            // Only now: Unity silently drops these when the body is inactive.
            // Precaution: a sleeping body may miss a new drive target, although no test has shown it.
            foreach (ArticulationBody part in parts)
                part.sleepThreshold = 0f;
            // Shared by the whole articulation, so the root is enough.
            parts[0].solverIterations = settings.SolverIterations;
            return new Creature(genome, parts, settings);
        }

        private static float LongestLeg(Genome genome)
        {
            float longest = 0f;
            for (int leg = 0; leg < QuadrupedTemplate.LegCount; leg++)
                longest = Mathf.Max(longest, genome.Parts[QuadrupedTemplate.UpperPart(leg)].SizeY
                    + genome.Parts[QuadrupedTemplate.LowerPart(leg)].SizeY);
            return longest;
        }

        private static ArticulationBody AddBody(GameObject part, PartGene gene)
        {
            part.layer = CreatureLayer;
            part.AddComponent<BoxCollider>().size = new Vector3(gene.SizeX, gene.SizeY, gene.SizeZ);

            ArticulationBody body = part.AddComponent<ArticulationBody>();
            body.mass = gene.SizeX * gene.SizeY * gene.SizeZ * QuadrupedTemplate.Density;
            body.excludeLayers = 1 << CreatureLayer;
            return body;
        }

        private static void AddJoint(ArticulationBody body, PartGene gene, SimSettings settings)
        {
            // Joint on the middle of the part's top face; its X axis is turned onto world z.
            var anchor = new Vector3(0f, gene.SizeY / 2f, 0f);
            Quaternion rotation = Quaternion.FromToRotation(Vector3.right, Vector3.forward);

            body.jointType = ArticulationJointType.RevoluteJoint;
            body.matchAnchors = false;
            body.anchorPosition = anchor;
            body.anchorRotation = rotation;
            body.parentAnchorPosition = body.transform.localPosition + anchor;
            body.parentAnchorRotation = rotation;

            body.twistLock = ArticulationDofLock.LimitedMotion;
            float limit = gene.JointLimit * Mathf.Rad2Deg;
            ArticulationDrive drive = body.xDrive;
            drive.lowerLimit = -limit;
            drive.upperLimit = limit;
            drive.stiffness = (float)settings.Stiffness;
            drive.damping = (float)settings.Damping;
            drive.forceLimit = (float)settings.ForceLimit;
            drive.target = 0f;
            body.xDrive = drive;
        }
    }
}
