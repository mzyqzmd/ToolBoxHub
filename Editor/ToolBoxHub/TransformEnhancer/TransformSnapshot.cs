using UnityEngine;

namespace ToolBoxHub.TransformEnhancer
{
    /// <summary>Transform 的本地 TRS 不可变快照。</summary>
    public readonly struct TransformSnapshot
    {
        public Vector3 LocalPosition { get; }
        public Quaternion LocalRotation { get; }
        public Vector3 LocalScale { get; }

        public TransformSnapshot(Vector3 localPosition_, Quaternion localRotation_, Vector3 localScale_)
        {
            LocalPosition = localPosition_;
            LocalRotation = localRotation_;
            LocalScale = localScale_;
        }

        public static TransformSnapshot Capture(Transform transform_)
            => new TransformSnapshot(transform_.localPosition, transform_.localRotation, transform_.localScale);

        public void Apply(Transform transform_)
        {
            transform_.localPosition = LocalPosition;
            transform_.localRotation = LocalRotation;
            transform_.localScale = LocalScale;
        }
    }
}
