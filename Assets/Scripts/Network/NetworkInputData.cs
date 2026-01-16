using UnityEngine;
using Fusion;

namespace FusionGame
{
    /// <summary>
    /// 网络输入数据 - 用于 Fusion 输入同步
    /// </summary>
    public struct NetworkInputData : INetworkInput
    {
        public const int JUMP = 0;
        public const int RUN = 1;
        public const int SWITCH_NPC = 2;

        public Vector2 moveDirection;
        public NetworkButtons buttons;
        
        // C键切换NPC（StudentCouncil玩家使用）
        public bool IsCSwitched;
    }
}
