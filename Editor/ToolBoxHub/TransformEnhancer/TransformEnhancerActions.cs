using System;
using UnityEditor;
using UnityEngine;

namespace ToolBoxHub.TransformEnhancer
{
    /// <summary>Transform 增强命令：统一收口旋转与缩放随机、复位、复制、粘贴及 Undo 应用。</summary>
    public static class TransformEnhancerActions
    {
        private const float _rotationDeltaMin = -180f;
        private const float _rotationDeltaMax = 180f;
        private const float _scaleMultiplierMin = 0.5f;
        private const float _scaleMultiplierMax = 1.5f;

        #region 对外动作
        public static void RandomizeRotation(Transform[] transforms_)
            => ApplySnapshots(transforms_, CreateRandomizedRotationSnapshot, "Randomize Rotation");

        public static void RandomizeScale(Transform[] transforms_)
            => ApplySnapshots(transforms_, CreateRandomizedScaleSnapshot, "Randomize Scale");

        public static void Reset(Transform[] transforms_)
            => ApplySnapshots(transforms_, CreateResetSnapshot, "Reset Transform");

        public static void Copy(Transform transform_) => TransformClipboard.Copy(transform_);

        public static void Paste(Transform[] transforms_)
        {
            if (!TransformClipboard.HasSnapshot) return;
            ApplySnapshots(transforms_, CreatePastedSnapshot, "Paste Transform");
        }
        #endregion

        #region 内部应用
        private static void ApplySnapshots(Transform[] transforms_, Func<Transform, TransformSnapshot> snapshotFactory_, string undoName_)
        {
            if (transforms_ == null || transforms_.Length == 0) return;
            Undo.SetCurrentGroupName(undoName_);
            int group = Undo.GetCurrentGroup();
            foreach (Transform transform_ in transforms_)
            {
                if (!transform_) continue;
                Undo.RecordObject(transform_, undoName_);
                snapshotFactory_(transform_).Apply(transform_);
                if (PrefabUtility.IsPartOfPrefabInstance(transform_)) PrefabUtility.RecordPrefabInstancePropertyModifications(transform_);
                EditorUtility.SetDirty(transform_);
            }
            Undo.CollapseUndoOperations(group);
        }

        private static TransformSnapshot CreateRandomizedRotationSnapshot(Transform transform_)
        {
            Vector3 rotationDelta = new Vector3(
                UnityEngine.Random.Range(_rotationDeltaMin, _rotationDeltaMax),
                UnityEngine.Random.Range(_rotationDeltaMin, _rotationDeltaMax),
                UnityEngine.Random.Range(_rotationDeltaMin, _rotationDeltaMax));
            Quaternion rotation = Quaternion.Euler(transform_.localEulerAngles + rotationDelta);
            return new TransformSnapshot(transform_.localPosition, rotation, transform_.localScale);
        }

        private static TransformSnapshot CreateRandomizedScaleSnapshot(Transform transform_)
        {
            float scaleMultiplier = UnityEngine.Random.Range(_scaleMultiplierMin, _scaleMultiplierMax);
            return new TransformSnapshot(transform_.localPosition, transform_.localRotation, transform_.localScale * scaleMultiplier);
        }

        private static TransformSnapshot CreateResetSnapshot(Transform transform_)
            => new TransformSnapshot(Vector3.zero, Quaternion.identity, Vector3.one);

        private static TransformSnapshot CreatePastedSnapshot(Transform transform_)
            => TransformClipboard.Snapshot;
        #endregion
    }
}
