using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Serialization;

namespace Akila.FPSFramework
{
    public class ParametricMover : MonoBehaviour
    {
        [Header("Physics")]
        [SerializeField] float gravity = 9.81f;
        [SerializeField] float drag = 0.1f;

        [Header("State")]
        public Vector3 startPosition = Vector3.zero;
        public bool autoMove = true;

        [FormerlySerializedAs("time")]
        public float travelTime;

        public Vector3 velocity { get; set; }

        private readonly List<Vector3> pastPositions = new List<Vector3>();

        public bool isActive { get; set; } = true;

        public void StartMoving(Vector3 startPosition, Vector3 velocity)
        {
            travelTime = 0;
            this.startPosition = startPosition;
            this.velocity = velocity;
        }

        private void OnEnable()
        {
            pastPositions.Clear();
        }

        private void OnDisable()
        {
            pastPositions.Clear();
        }

        private Vector3 currentPos;

        private void Update()
        {
            if (isActive)
            {
                currentPos = GetPositionAtTime(travelTime);
                transform.position = currentPos;
            }

#if UNITY_EDITOR
            if (isDebugActive)
            {
                RecordPastPath(currentPos);
                DrawPastPath();
                DrawFuturePath(travelTime);
            }
#endif

            if (autoMove && isActive)
                travelTime += Time.deltaTime;
        }

        private void OnDrawGizmos()
        {
            if (!isDebugActive) return;

            Gizmos.color = Color.blue;

            Gizmos.DrawLine(transform.position, transform.position + velocity);

            Gizmos.DrawSphere(transform.position + velocity, 0.1f);
        }

        void RecordPastPath(Vector3 pos)
        {
            if (pastPositions.Count == 0 ||
                Vector3.Distance(pastPositions[pastPositions.Count - 1], pos) > 0.01f)
            {
                pastPositions.Add(pos);
            }
        }

        void DrawPastPath()
        {
            for (int i = 1; i < pastPositions.Count; i++)
            {
                Debug.DrawLine(pastPositions[i - 1], pastPositions[i], Color.red);
            }
        }

        void DrawFuturePath(float currentTime)
        {
            float step = 2 / 50;

            Vector3 prev = GetPositionAtTime(currentTime);

            for (int i = 1; i <= 50; i++)
            {
                float t = currentTime + step * i;
                Vector3 next = GetPositionAtTime(t);

                Debug.DrawLine(prev, next, Color.green);
                prev = next;
            }
        }

        [ContextMenu("Toggle Debug")]
        private void ToggleDebug()
        {
            isDebugActive = !isDebugActive;
        }

        private bool isDebugActive = true;

        public Vector3 GetPositionAtTime(float t)
        {
            float k = Mathf.Max(drag, 0.0001f);
            float exp = Mathf.Exp(-k * t);

            Vector3 gravityVec = Vector3.down * gravity;

            Vector3 term1 = (velocity / k) * (1f - exp);
            Vector3 term2 = (gravityVec / k) * t;
            Vector3 term3 = (gravityVec / (k * k)) * (exp - 1f);

            return startPosition + term1 + term2 + term3;
        }
    }
}