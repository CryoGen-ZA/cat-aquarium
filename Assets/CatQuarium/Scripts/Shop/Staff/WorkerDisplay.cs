using CatQuarium.Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace CatQuarium.Shop.Staff
{
    /// <summary>
    /// What can be seen of the worker on every machine: the bubble over its head, and the mop or sponge it works with.
    /// </summary>
    public class WorkerDisplay : MonoBehaviour
    {
        private const float MopSwingDegrees = 25f;
        private const float MopSwingSpeed = 6f;
        private const float ScrubRadius = 0.15f;
        private const float ScrubSpeed = 8f;

        [SerializeField] private Worker worker;
        [Tooltip("Turned from side to side while mopping.")]
        [SerializeField] private Transform mop;
        [Tooltip("Shown, and moved in circles, while cleaning a tank.")]
        [SerializeField] private Transform sponge;
        [SerializeField] private GameObject bubble;
        [SerializeField] private UIDocument bubbleDocument;
        [SerializeField] private DocumentLabel bubbleText;

        private Quaternion _mopRest;
        private Vector3 _spongeRest;
        private bool _stale;

        private void Awake()
        {
            _mopRest = mop.localRotation;
            _spongeRest = sponge.localPosition;
        }

        private void OnEnable()
        {
            worker.Changed += MarkStale;
            _stale = true;
        }

        private void OnDisable()
        {
            worker.Changed -= MarkStale;
        }

        private void LateUpdate()
        {
            if (!worker.IsSpawned) return;

            WorkerActivity activity = worker.Activity;
            if (_stale)
            {
                _stale = false;
                Show(activity);
            }

            if (activity == WorkerActivity.Mopping)
            {
                float swing = Mathf.Sin(Time.time * MopSwingSpeed) * MopSwingDegrees;
                mop.localRotation = Quaternion.Euler(0f, swing, 0f) * _mopRest;
            }
            else if (activity == WorkerActivity.CleaningTank)
            {
                float turn = Time.time * ScrubSpeed;
                sponge.localPosition = _spongeRest + new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f) * ScrubRadius;
            }

            Camera view = Camera.main;
            if (view == null) return;

            Vector3 away = bubble.transform.position - view.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.01f)
            {
                bubble.transform.rotation = Quaternion.LookRotation(away);
            }
        }

        private void Show(WorkerActivity activity)
        {
            bool scrubbing = activity == WorkerActivity.CleaningTank;
            sponge.gameObject.SetActive(scrubbing);
            mop.gameObject.SetActive(!scrubbing);
            mop.localRotation = _mopRest;

            string doing = Describe(activity);
            bubbleText.Text = doing == null ? worker.DisplayName : $"{worker.DisplayName}\n<i>{doing}</i>";
            // The bubble is shared with customers, who also show how patient they are.
            bubbleDocument.rootVisualElement?.Q("patience")?.AddToClassList("hidden");
        }

        private static string Describe(WorkerActivity activity)
        {
            switch (activity)
            {
                case WorkerActivity.Mopping: return "Mopping";
                case WorkerActivity.CleaningTank: return "Cleaning the glass";
                case WorkerActivity.Leaving: return "See you tomorrow!";
                default: return null;
            }
        }

        private void MarkStale()
        {
            _stale = true;
        }
    }
}
