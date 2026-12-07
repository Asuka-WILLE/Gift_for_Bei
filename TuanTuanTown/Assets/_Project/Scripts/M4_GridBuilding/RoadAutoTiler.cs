using System;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Resolves 4-neighbor orthogonal road connectivity bitmasks into exact RoadShape + Y-axis rotation.
    /// Supports calibrated base-arm masks inspected from imported Unity FBX geometry so seams never misalign.
    /// </summary>
    public static class RoadAutoTiler
    {
        public readonly struct TileMatch
        {
            public readonly RoadShape Shape;
            public readonly float YawDegrees;

            public TileMatch(RoadShape shape, float yawDegrees)
            {
                Shape = shape;
                YawDegrees = yawDegrees;
            }
        }

        /// <summary>
        /// Rotates a 4-bit (N=1, E=2, S=4, W=8) mask clockwise around Unity +Y by steps * 90 deg.
        /// Note: In Unity left-handed coords (+Y up), +90 deg clockwise around +Y maps:
        ///   North (+Z) -> East (+X)
        ///   East  (+X) -> South (-Z)
        ///   South (-Z) -> West (-X)
        ///   West  (-X) -> North (+Z)
        /// </summary>
        public static RoadNeighborMask RotateMaskClockwise(RoadNeighborMask mask, int steps90)
        {
            int steps = ((steps90 % 4) + 4) % 4;
            int m = (int)mask & 0xF;
            for (int i = 0; i < steps; i++)
            {
                int next = 0;
                if ((m & (int)RoadNeighborMask.North) != 0) next |= (int)RoadNeighborMask.East;
                if ((m & (int)RoadNeighborMask.East) != 0) next |= (int)RoadNeighborMask.South;
                if ((m & (int)RoadNeighborMask.South) != 0) next |= (int)RoadNeighborMask.West;
                if ((m & (int)RoadNeighborMask.West) != 0) next |= (int)RoadNeighborMask.North;
                m = next;
            }
            return (RoadNeighborMask)m;
        }

        public static TileMatch Resolve(RoadNeighborMask targetMask, GridBuildingConfigSO config = null)
        {
            int straightBase = config != null ? config.straightBaseMask : (int)(RoadNeighborMask.North | RoadNeighborMask.South);
            int cornerBase = config != null ? config.cornerBaseMask : (int)(RoadNeighborMask.North | RoadNeighborMask.West);
            int tBase = config != null ? config.tBaseMask : (int)(RoadNeighborMask.North | RoadNeighborMask.East | RoadNeighborMask.West);
            int endBase = config != null ? config.endBaseMask : (int)RoadNeighborMask.North;

            int m = (int)targetMask & 0xF;
            int count = CountBits(m);

            switch (count)
            {
                case 0:
                {
                    // Isolated single tile: point End south (-Z) toward default camera for tidy silhouette
                    float yaw = FindRotationMatching((RoadNeighborMask)endBase, RoadNeighborMask.South);
                    return new TileMatch(RoadShape.End, yaw);
                }
                case 1:
                {
                    float yaw = FindRotationMatching((RoadNeighborMask)endBase, (RoadNeighborMask)m);
                    return new TileMatch(RoadShape.End, yaw);
                }
                case 2:
                {
                    bool isOpposite = m == (int)(RoadNeighborMask.North | RoadNeighborMask.South) ||
                                      m == (int)(RoadNeighborMask.East | RoadNeighborMask.West);
                    if (isOpposite)
                    {
                        float yaw = FindRotationMatching((RoadNeighborMask)straightBase, (RoadNeighborMask)m);
                        return new TileMatch(RoadShape.Straight, yaw);
                    }
                    else
                    {
                        float yaw = FindRotationMatching((RoadNeighborMask)cornerBase, (RoadNeighborMask)m);
                        return new TileMatch(RoadShape.Corner, yaw);
                    }
                }
                case 3:
                {
                    float yaw = FindRotationMatching((RoadNeighborMask)tBase, (RoadNeighborMask)m);
                    return new TileMatch(RoadShape.T, yaw);
                }
                case 4:
                default:
                    return new TileMatch(RoadShape.Cross, 0f);
            }
        }

        private static float FindRotationMatching(RoadNeighborMask baseMask, RoadNeighborMask desiredMask)
        {
            for (int step = 0; step < 4; step++)
            {
                if (RotateMaskClockwise(baseMask, step) == desiredMask)
                {
                    return step * 90f;
                }
            }
            return 0f;
        }

        private static int CountBits(int mask)
        {
            int c = 0;
            for (int i = 0; i < 4; i++)
            {
                if ((mask & (1 << i)) != 0) c++;
            }
            return c;
        }
    }
}
