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
        [Tooltip("A dashed centre line. Roads only.")]
        [SerializeField] private bool centreLine = true;
        [Tooltip("How far along the first spline each crossing's middle is. Roads only.")]
        [SerializeField] private float[] crossings = new float[0];
        [Tooltip("Lie on the terrain rather than at the height of the spline.")]
        [SerializeField] private bool followTerrain = true;

        [Header("Materials")]
        [SerializeField] private Material surface;
        [SerializeField] private Material pavement;
        [SerializeField] private Material paint;

        public RoadKind Kind => kind;
        public float Width => width;
        public float PavementWidth => kind == RoadKind.Road ? pavementWidth : 0f;
        public bool CentreLine => kind == RoadKind.Road && centreLine;
        public float[] Crossings => crossings;
        public bool FollowTerrain => followTerrain;
        public Material Surface => surface;
        public Material Pavement => pavement;
        public Material Paint => paint;
    }
}
