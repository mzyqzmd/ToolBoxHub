using UnityEngine;

namespace ToolBoxHub.TransformEnhancer
{
    /// <summary>会话内 Transform 剪贴板，仅保存最近一次复制的本地 TRS。</summary>
    public static class TransformClipboard
    {
        private static TransformSnapshot? _snapshot;

        public static bool HasSnapshot => _snapshot.HasValue;
        public static TransformSnapshot Snapshot => _snapshot ?? default;

        public static void Copy(Transform transform_) => _snapshot = TransformSnapshot.Capture(transform_);
    }
}
