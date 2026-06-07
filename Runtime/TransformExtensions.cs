// Author: Umo <3356455519@qq.com>

using UnityEngine;

namespace Umo.Core
{
    public static class TransformExtensions
    {
        /// <summary>
        /// 重置 Transform 的本地位置、旋转和缩放
        /// </summary>
        public static void ResetLocal(this Transform trans)
        {
            trans.localPosition = Vector3.zero;
            trans.localRotation = Quaternion.identity;
            trans.localScale = Vector3.one;
        }
    }

}
