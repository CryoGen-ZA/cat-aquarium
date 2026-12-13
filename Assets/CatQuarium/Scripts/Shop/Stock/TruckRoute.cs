using System.Collections.Generic;
using UnityEngine;

namespace CatQuarium.Shop.Stock
{
    /// <summary>
    /// The truck's way in and out of the yard, as a list of steps: drive along the road, turn, reverse in; and later pull
    /// out, turn and drive off. Pure data, so it can be tested.
    /// </summary>
    public static class TruckRoute
    {
        /// <summary>One leg: move to a point, or (speed 0) turn on the spot, ending facing a way.</summary>
        public readonly struct Step
        {
            public Step(Vector3 to, float speed, bool faceMotion, Quaternion facing)
            {
                To = to;
                Speed = speed;
                FaceMotion = faceMotion;
                Facing = facing;
            }

            public Vector3 To { get; }
            /// Metres a second; 0 turns on the spot.
            public float Speed { get; }
            /// Face the way it is moving, rather than the fixed way in <see cref="Facing"/>.
            public bool FaceMotion { get; }
            public Quaternion Facing { get; }
        }

        /// <summary>
        /// From the road, past the turning point and backwards into the parking spot. The truck ends facing the way
        /// <paramref name="parkFacing"/> says (cab towards the road) with its rear to the shop.
        /// </summary>
        public static List<Step> Arrive(Vector3 start, Vector3 turn, Vector3 park, Quaternion parkFacing,
            float driveSpeed, float creepSpeed)
        {
            return new List<Step>
            {
                new Step(turn, driveSpeed, true, Quaternion.identity),
                new Step(turn, 0f, false, parkFacing),
                new Step(park, creepSpeed, false, parkFacing)
            };
        }

        /// From the parking spot forward to the turning point, round and away down the road.
        public static List<Step> Leave(Vector3 turn, Vector3 park, Quaternion parkFacing, Vector3 exit,
            float driveSpeed, float creepSpeed)
        {
            Vector3 away = exit - turn;
            away.y = 0f;
            return new List<Step>
            {
                new Step(turn, creepSpeed, false, parkFacing),
                new Step(turn, 0f, false, Quaternion.LookRotation(away)),
                new Step(exit, driveSpeed, true, Quaternion.identity)
            };
        }

        /// Whether a point, in the truck's own space, is on the loading bed. The box is centred on the origin.
        public static bool IsOnBed(Vector3 local, Vector3 size)
        {
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.y) <= size.y * 0.5f
                && Mathf.Abs(local.z) <= size.z * 0.5f;
        }
    }
}
