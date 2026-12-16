using UnityEngine;
using UnityEngine.Splines;

namespace CatQuarium.Environment.World
{
    /// A road or path drawn along the splines beside it. The Editor makes its meshes, which are saved in the scene.
    /// Distances are in metres.
    [RequireComponent(typeof(SplineContainer))]
    public class Road : MonoBehaviour
    {
        [SerializeField] private RoadKind kind;
        [SerializeField, Min(0.5f)] private float width = 7f;
        [Tooltip("Width of the pavement on each side. 0 for none. Roads only.")]
        [SerializeField, Min(0f)] private float pavementWidth = 3f;
        [Tooltip("How far the pavement stands above the road, in metres. Roads only.")]
        [SerializeField, Min(0.03f)] private float pavementHeight = 0.12f;
        [Tooltip("A dashed centre line. Roads only.")]
        [SerializeField] private bool centreLine = true;
        [Tooltip("How far along the first spline each crossing's middle is. Roads only.")]
        [SerializeField] private float[] crossings = new float[0];
        [Tooltip("Lie on the terrain rather than at the height of the spline.")]
        [SerializeField] private bool followTerrain = true;
        [Tooltip("Metres to raise the road above the terrain, or above the spline if it does not follow the terrain. "
            + "Raise it a little if the ground shows through from a distance.")]
        [SerializeField] private float heightOffset;

        [Header("Materials")]
        [SerializeField] private Material surface;
        [SerializeField] private Material pavement;
        [SerializeField] private Material paint;

        public RoadKind Kind => kind;
        public float Width => width;
        public float PavementWidth => kind == RoadKind.Road ? pavementWidth : 0f;
        public float PavementHeight => pavementHeight;
        public bool CentreLine => kind == RoadKind.Road && centreLine;
        public float[] Crossings => crossings;
        public bool FollowTerrain => followTerrain;
        public float HeightOffset => heightOffset;
        public Material Surface => surface;
        public Material Pavement => pavement;
        public Material Paint => paint;
    }
}
