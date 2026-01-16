using UnityEngine;
using Fusion;
using FusionGame;

namespace FusionGame
{
    /// <summary>
    /// 网络游戏状态管理器 - 同步胜利/失败状态
    /// </summary>
    public class NetworkGameStateManager : NetworkBehaviour
    {
        public enum GameResult
        {
            None = 0,
            Victory = 1,
            Defeat = 2
        }

        [Networked] public GameResult Player1Result { get; set; } = GameResult.None;
        [Networked] public GameResult Player2Result { get; set; } = GameResult.None;

        private static NetworkGameStateManager _instance;
        public static NetworkGameStateManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<NetworkGameStateManager>();
                }
                return _instance;
            }
        }

        private GameResult lastPlayer1Result = GameResult.None;
        private GameResult lastPlayer2Result = GameResult.None;

        public override void Spawned()
        {
            // 无论是否有StateAuthority，都设置为单例（客户端也需要访问）
            if (_instance != null && _instance != this)
            {
                Debug.LogWarning("NetworkGameStateManager: 检测到多个实例，保留新的");
                FileLogger.Log("NetworkGameStateManager: 检测到多个实例，保留新的");
                if (_instance.Object != null && _instance.Object.IsValid && Object.HasStateAuthority)
                {
                    Runner.Despawn(_instance.Object);
                }
            }
            _instance = this;
            Debug.Log($"NetworkGameStateManager: 已生成并设置为单例 (HasStateAuthority: {Object.HasStateAuthority}, Object.IsValid: {Object?.IsValid}, Runner.IsRunning: {Object?.Runner?.IsRunning})");
            FileLogger.Log($"NetworkGameStateManager: 已生成并设置为单例 (HasStateAuthority: {Object.HasStateAuthority}, Object.IsValid: {Object?.IsValid}, Runner.IsRunning: {Object?.Runner?.IsRunning})");
        }

        public override void FixedUpdateNetwork()
        {
            // 检查游戏结果是否改变
            if (Player1Result != lastPlayer1Result || Player2Result != lastPlayer2Result)
            {
                lastPlayer1Result = Player1Result;
                lastPlayer2Result = Player2Result;
                OnGameResultChanged();
            }
        }

        /// <summary>
        /// 发送胜利消息（RPC）
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.All)]
        public void RPC_PlayerVictory(PlayerRef player)
        {
            Debug.Log($"NetworkGameStateManager: 收到玩家 {player} 的胜利消息");
            FileLogger.Log($"NetworkGameStateManager: 收到玩家 {player} 的胜利消息");
            
            // 确定是Player1还是Player2
            if (Object.Runner != null)
            {
                int playerIndex = 0;
                foreach (var p in Object.Runner.ActivePlayers)
                {
                    if (p == player)
                    {
                        if (playerIndex == 0)
                        {
                            Player1Result = GameResult.Victory;
                            FileLogger.Log($"NetworkGameStateManager: 设置Player1Result为Victory");
                        }
                        else if (playerIndex == 1)
                        {
                            Player2Result = GameResult.Victory;
                            FileLogger.Log($"NetworkGameStateManager: 设置Player2Result为Victory");
                        }
                        break;
                    }
                    playerIndex++;
                }
            }

            // 通知本地玩家处理胜利/失败
            OnGameResultChanged();
        }

        /// <summary>
        /// 发送失败消息（RPC）
        /// </summary>
        [Rpc(RpcSources.All, RpcTargets.All)]
        public void RPC_PlayerDefeat(PlayerRef player)
        {
            Debug.Log($"NetworkGameStateManager: 收到玩家 {player} 的失败消息");
            FileLogger.Log($"NetworkGameStateManager: 收到玩家 {player} 的失败消息");
            
            // 确定是Player1还是Player2
            if (Object.Runner != null)
            {
                int playerIndex = 0;
                foreach (var p in Object.Runner.ActivePlayers)
                {
                    if (p == player)
                    {
                        if (playerIndex == 0)
                        {
                            Player1Result = GameResult.Defeat;
                            FileLogger.Log($"NetworkGameStateManager: 设置Player1Result为Defeat");
                        }
                        else if (playerIndex == 1)
                        {
                            Player2Result = GameResult.Defeat;
                            FileLogger.Log($"NetworkGameStateManager: 设置Player2Result为Defeat");
                        }
                        break;
                    }
                    playerIndex++;
                }
            }

            // 通知本地玩家处理胜利/失败
            OnGameResultChanged();
        }

        /// <summary>
        /// 当游戏结果改变时调用
        /// </summary>
        void OnGameResultChanged()
        {
            if (Object.Runner == null || Object.Runner.LocalPlayer == null) return;

            // 确定本地玩家是Player1还是Player2
            int localPlayerIndex = -1;
            int index = 0;
            foreach (var p in Object.Runner.ActivePlayers)
            {
                if (p == Object.Runner.LocalPlayer)
                {
                    localPlayerIndex = index;
                    break;
                }
                index++;
            }

            if (localPlayerIndex < 0) return;

            // 检查对方玩家的结果
            GameResult otherResult = (localPlayerIndex == 0) ? Player2Result : Player1Result;

            // 如果对方胜利，本地失败（直接显示失败界面）
            if (otherResult == GameResult.Victory)
            {
                Debug.Log("NetworkGameStateManager: 对方胜利，本地失败");
                FileLogger.Log("NetworkGameStateManager: 对方胜利，本地失败");
                GameOverUIController gameOverUI = FindObjectOfType<GameOverUIController>();
                if (gameOverUI != null)
                {
                    Time.timeScale = 0f;
                    gameOverUI.ShowGameOver();
                    FileLogger.Log("NetworkGameStateManager: 已显示失败界面");
                }
                else
                {
                    FileLogger.Log("NetworkGameStateManager: 未找到GameOverUIController");
                    Debug.LogError("NetworkGameStateManager: 未找到GameOverUIController");
                }
            }
            // 如果对方失败，本地胜利（直接显示胜利界面）
            else if (otherResult == GameResult.Defeat)
            {
                Debug.Log("NetworkGameStateManager: 对方失败，本地胜利");
                FileLogger.Log("NetworkGameStateManager: 对方失败，本地胜利");
                GameVictoryUIController victoryUI = FindObjectOfType<GameVictoryUIController>();
                if (victoryUI != null)
                {
                    // 获取手机数量和金币
                    int phoneCount = 0;
                    PlayerPhoneSystem phoneSystem = FindObjectOfType<PlayerPhoneSystem>();
                    if (phoneSystem != null)
                    {
                        phoneCount = Mathf.RoundToInt(phoneSystem.GetPhoneCount());
                    }
                    int coinsEarned = phoneCount * 10; // 一部手机=10金币
                    
                    Time.timeScale = 0f;
                    victoryUI.ShowVictory(phoneCount, coinsEarned);
                    FileLogger.Log($"NetworkGameStateManager: 已显示胜利界面 (手机: {phoneCount}, 金币: {coinsEarned})");
                }
                else
                {
                    FileLogger.Log("NetworkGameStateManager: 未找到GameVictoryUIController");
                    Debug.LogError("NetworkGameStateManager: 未找到GameVictoryUIController");
                }
            }
        }

        /// <summary>
        /// 发送本地玩家的胜利消息
        /// </summary>
        public void SendVictory()
        {
            if (Object != null && Object.IsValid && Object.Runner != null && Object.Runner.IsRunning)
            {
                if (Object.Runner.LocalPlayer != null)
                {
                    Debug.Log($"NetworkGameStateManager: 发送胜利消息 - LocalPlayer: {Object.Runner.LocalPlayer}");
                    FileLogger.Log($"NetworkGameStateManager: 发送胜利消息 - LocalPlayer: {Object.Runner.LocalPlayer}");
                    RPC_PlayerVictory(Object.Runner.LocalPlayer);
                }
                else
                {
                    Debug.LogWarning("NetworkGameStateManager: LocalPlayer为null，无法发送胜利消息");
                    FileLogger.Log("NetworkGameStateManager: LocalPlayer为null，无法发送胜利消息");
                }
            }
            else
            {
                Debug.LogWarning($"NetworkGameStateManager: 无法发送胜利消息 - Object.IsValid: {Object?.IsValid}, Runner.IsRunning: {Object?.Runner?.IsRunning}");
                FileLogger.Log($"NetworkGameStateManager: 无法发送胜利消息 - Object.IsValid: {Object?.IsValid}, Runner.IsRunning: {Object?.Runner?.IsRunning}");
            }
        }

        /// <summary>
        /// 发送本地玩家的失败消息
        /// </summary>
        public void SendDefeat()
        {
            if (Object != null && Object.IsValid && Object.Runner != null && Object.Runner.IsRunning)
            {
                if (Object.Runner.LocalPlayer != null)
                {
                    Debug.Log($"NetworkGameStateManager: 发送失败消息 - LocalPlayer: {Object.Runner.LocalPlayer}");
                    FileLogger.Log($"NetworkGameStateManager: 发送失败消息 - LocalPlayer: {Object.Runner.LocalPlayer}");
                    RPC_PlayerDefeat(Object.Runner.LocalPlayer);
                }
                else
                {
                    Debug.LogWarning("NetworkGameStateManager: LocalPlayer为null，无法发送失败消息");
                    FileLogger.Log("NetworkGameStateManager: LocalPlayer为null，无法发送失败消息");
                }
            }
            else
            {
                Debug.LogWarning($"NetworkGameStateManager: 无法发送失败消息 - Object.IsValid: {Object?.IsValid}, Runner.IsRunning: {Object?.Runner?.IsRunning}");
                FileLogger.Log($"NetworkGameStateManager: 无法发送失败消息 - Object.IsValid: {Object?.IsValid}, Runner.IsRunning: {Object?.Runner?.IsRunning}");
            }
        }
    }
}
