using UnityEngine;
using Fusion;
using System.Collections;

namespace FusionGame
{
/// <summary>
/// Fusion 网络NPC控制器 - 同步NPC行为和玩家控制
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FusionNPC : NetworkBehaviour
{
    [Header("NPC设置")]
    public float wanderSpeed = 3f;
    public float chaseSpeed = 6f;
    public float jumpSpeed = 8f;
    public float gravity = 20f;
    public float rotationSpeed = 5f;
    public float chaseRotationSpeed = 25f;

    [Header("检测设置")]
    public float detectionRange = 10f;
    public LayerMask playerLayer;

    private CharacterController controller;
    private Vector3 moveDirection = Vector3.zero;
    private bool isGrounded = false;

    [Networked] public bool IsControlled { get; set; } = false;
    [Networked] public float ControlHorizontal { get; set; } = 0f;
    [Networked] public float ControlVertical { get; set; } = 0f;
    [Networked] public bool ControlRunning { get; set; } = false;
    [Networked] public bool ControlJump { get; set; } = false;
    [Networked] public float ControlSpeedBonus { get; set; } = 1f;

    private enum NPCState
    {
        Wandering,
        Chasing,
        Controlled
    }

    private NPCState currentState = NPCState.Wandering;
    private Transform targetPlayer = null;
    private Vector3 wanderTarget = Vector3.zero;
    private float wanderTimer = 0f;
    
    [Header("游荡设置")]
    public float wanderRadius = 10f; // 游荡半径
    private Vector3 initialPosition; // 初始位置

    // 引用原有的 NPCController（如果存在）
    private NPCController npcController;
    
    // 渲染器检查相关
    private float lastRendererCheckTime = 0f;
    private const float RendererCheckInterval = 2f; // 每2秒检查一次渲染器

    public override void Spawned()
    {
        // 核心修改：NPC不需要网络同步，它们应该像单人游戏一样工作
        // 只传输胜利/失败信息，不需要传输NPC位置或状态
        // 所以直接禁用FusionNPC，让NPCController正常工作
        FileLogger.Log($"[关键] FusionNPC: NPC不需要网络同步，禁用FusionNPC，让NPCController正常工作（像单人游戏一样）");
        this.enabled = false;
        
        // 确保NPCController是启用的
        NPCController npcController = GetComponent<NPCController>();
        if (npcController != null && !npcController.enabled)
        {
            npcController.enabled = true;
        }
        
        // 确保所有渲染器都是启用的（防止NPC隐身）
        EnableAllRenderers();
        
        // 核心修改：NPC不需要网络同步，直接返回，让NPCController正常工作
        // 注意：NPC不需要网络同步，所以直接返回，让NPCController正常工作
        // 所有后续的网络同步代码都被移除了
    }

    // FixedUpdateNetwork 已禁用，因为NPC不需要网络同步
    public override void FixedUpdateNetwork()
    {
        // NPC不需要网络同步，直接返回
        return;
    }

    void HandleControlledMovement()
    {
        // 检查游戏阶段限制（第一二圈不能自由移动）
        if (!CanMoveFreely())
        {
            // 第一二圈：限制在初始位置附近移动
            Vector3 toCenter = transform.position - initialPosition;
            toCenter.y = 0f;
            float distanceToCenter = toCenter.magnitude;
            
            // 如果超出范围，强制返回
            if (distanceToCenter > wanderRadius)
            {
                Vector3 returnDirection = (initialPosition - transform.position).normalized;
                returnDirection.y = 0f;
                moveDirection = returnDirection * wanderSpeed;
            }
            else
            {
                // 在范围内，允许移动
                Vector3 forward = transform.forward;
                Vector3 right = transform.right;
                moveDirection = (forward * ControlVertical + right * ControlHorizontal).normalized;
                
                // 应用速度（带加成）
                float speed = ControlRunning ? chaseSpeed : wanderSpeed;
                speed *= ControlSpeedBonus;
                moveDirection *= speed;
            }
        }
        else
        {
            // 第三圈及以后：可以自由移动
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;
            moveDirection = (forward * ControlVertical + right * ControlHorizontal).normalized;
            
            // 应用速度（带加成）
            float speed = ControlRunning ? chaseSpeed : wanderSpeed;
            speed *= ControlSpeedBonus;
            moveDirection *= speed;
        }

        // 核心修复：跳跃（确保跳跃功能正常）
        if (ControlJump && isGrounded)
        {
            moveDirection.y = jumpSpeed;
            ControlJump = false; // 重置跳跃标志
            FileLogger.Log($"[关键] FusionNPC: {gameObject.name} 跳跃, jumpSpeed={jumpSpeed}, isGrounded={isGrounded}");
        }

        // 应用重力
        if (!isGrounded)
        {
            moveDirection.y -= gravity * Runner.DeltaTime;
        }

        // 移动
        controller.Move(moveDirection * Runner.DeltaTime);

        // 旋转朝向移动方向
        if (moveDirection.magnitude > 0.1f)
        {
            Vector3 lookDirection = moveDirection;
            lookDirection.y = 0f;
            if (lookDirection.magnitude > 0.1f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Runner.DeltaTime * chaseRotationSpeed);
            }
        }
    }

    private GameUIController cachedUIController = null;
    private float lastUIControllerCheckTime = 0f;
    private const float UIControllerCheckInterval = 1f; // 每秒检查一次，而不是每帧

    bool CanMoveFreely()
    {
        // 从 GameUIController 获取当前圈数
        // 使用缓存和间隔检查，避免每帧都查找（导致性能问题和大量日志）
        float currentTime = Time.time;
        if (cachedUIController == null || (currentTime - lastUIControllerCheckTime) > UIControllerCheckInterval)
        {
            cachedUIController = FindObjectOfType<GameUIController>();
            lastUIControllerCheckTime = currentTime;
        }
        
        if (cachedUIController != null)
        {
            int currentLap = cachedUIController.GetCurrentLap();
            return currentLap >= 2; // 第三圈及以后可以自由移动
        }
        
        // 如果找不到 GameUIController，默认允许移动（可能是场景刚加载）
        return true;
    }

    void HandleAutomaticBehavior()
    {
        // 检测玩家
        DetectPlayer();

        if (currentState == NPCState.Chasing && targetPlayer != null)
        {
            ChasePlayer();
        }
        else
        {
            Wander();
        }
    }

    void DetectPlayer()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, detectionRange, playerLayer);

        foreach (Collider col in colliders)
        {
            FusionPlayer player = col.GetComponent<FusionPlayer>();
            if (player != null && player.Role == FusionPlayer.PlayerRole.Runner)
            {
                targetPlayer = player.transform;
                currentState = NPCState.Chasing;
                return;
            }
        }

        // 如果玩家离开检测范围，停止追逐
        if (targetPlayer != null)
        {
            float distance = Vector3.Distance(transform.position, targetPlayer.position);
            if (distance > detectionRange * 1.5f)
            {
                targetPlayer = null;
                currentState = NPCState.Wandering;
                SetNewWanderTarget();
            }
        }
    }

    void ChasePlayer()
    {
        if (targetPlayer == null) return;

        // 检查游戏阶段限制（缓存查找结果）
        GameUIController uiController = FindObjectOfType<GameUIController>();
        int currentLap = 0;
        if (uiController != null)
        {
            currentLap = uiController.GetCurrentLap();
        }
        
        Vector3 direction = (targetPlayer.position - transform.position).normalized;
        direction.y = 0f;

        // 第一二圈：限制在范围内追逐
        if (currentLap < 2)
        {
            // 检查NPC是否超出范围
            Vector3 toCenter = transform.position - initialPosition;
            toCenter.y = 0f;
            float distanceToCenter = toCenter.magnitude;
            
            if (distanceToCenter > wanderRadius)
            {
                // 超出范围，返回中心
                direction = (initialPosition - transform.position).normalized;
                direction.y = 0f;
            }
        }

        moveDirection = direction * chaseSpeed;

        if (!isGrounded)
        {
            moveDirection.y -= gravity * Runner.DeltaTime;
        }

        controller.Move(moveDirection * Runner.DeltaTime);

        if (direction.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Runner.DeltaTime * chaseRotationSpeed);
        }
    }

    void Wander()
    {
        // 检查游戏阶段限制
        GameUIController uiController = FindObjectOfType<GameUIController>();
        int currentLap = uiController != null ? uiController.GetCurrentLap() : 0;
        
        // 第一二圈：在范围内游荡
        if (currentLap < 2)
        {
            // 检查是否超出范围
            Vector3 toCenter = transform.position - initialPosition;
            toCenter.y = 0f;
            float distanceToCenter = toCenter.magnitude;
            
            if (distanceToCenter > wanderRadius)
            {
                // 超出范围，返回中心
                Vector3 returnDirection = (initialPosition - transform.position).normalized;
                returnDirection.y = 0f;
                moveDirection = returnDirection * wanderSpeed;
                
                if (!isGrounded)
                {
                    moveDirection.y -= gravity * Runner.DeltaTime;
                }
                
                controller.Move(moveDirection * Runner.DeltaTime);
                
                if (returnDirection.magnitude > 0.1f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(returnDirection);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Runner.DeltaTime * rotationSpeed);
                }
                return;
            }
            
            // 在范围内，正常游荡
            float distanceToTarget = Vector3.Distance(transform.position, wanderTarget);
            
            // 如果目标超出范围，重新设置目标
            Vector3 toTarget = wanderTarget - initialPosition;
            toTarget.y = 0f;
            if (toTarget.magnitude > wanderRadius)
            {
                SetNewWanderTarget();
            }
            
            if (distanceToTarget < 1f || wanderTimer <= 0f)
            {
                SetNewWanderTarget();
            }
        }
        else
        {
            // 第三圈及以后：全图游荡
            float distanceToTarget = Vector3.Distance(transform.position, wanderTarget);
            if (distanceToTarget < 1f || wanderTimer <= 0f)
            {
                SetNewWanderTarget();
            }
        }

        wanderTimer -= Runner.DeltaTime;

        Vector3 direction = (wanderTarget - transform.position).normalized;
        direction.y = 0f;

        moveDirection = direction * wanderSpeed;

        if (!isGrounded)
        {
            moveDirection.y -= gravity * Runner.DeltaTime;
        }

        controller.Move(moveDirection * Runner.DeltaTime);

        if (direction.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Runner.DeltaTime * rotationSpeed);
        }
    }

    void SetNewWanderTarget()
    {
        // 使用缓存的 GameUIController，避免每帧查找
        int currentLap = 0;
        if (cachedUIController != null)
        {
            currentLap = cachedUIController.GetCurrentLap();
        }
        else
        {
            // 如果缓存为空，尝试查找一次（但不会频繁调用）
            float currentTime = Time.time;
            if ((currentTime - lastUIControllerCheckTime) > UIControllerCheckInterval)
            {
                cachedUIController = FindObjectOfType<GameUIController>();
                lastUIControllerCheckTime = currentTime;
                if (cachedUIController != null)
                {
                    currentLap = cachedUIController.GetCurrentLap();
                }
            }
        }
        
        if (currentLap < 2)
        {
            // 第一二圈：在初始位置附近游荡
            Vector2 randomCircle = Random.insideUnitCircle * wanderRadius;
            wanderTarget = initialPosition + new Vector3(randomCircle.x, 0f, randomCircle.y);
        }
        else
        {
            // 第三圈及以后：全图游荡
            Vector2 randomCircle = Random.insideUnitCircle * 50f; // 更大的范围
            wanderTarget = transform.position + new Vector3(randomCircle.x, 0f, randomCircle.y);
        }
        
        wanderTimer = Random.Range(3f, 8f);
    }

    /// <summary>
    /// 强制启用所有渲染器
    /// </summary>
    void EnableAllRenderers()
    {
        // 检查GameObject是否有效
        if (gameObject == null || !gameObject)
        {
            FileLogger.Log($"[关键] FusionNPC: EnableAllRenderers - GameObject无效或已销毁");
            return;
        }
        
        // 确保GameObject和所有子对象都是激活的
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
            FileLogger.Log($"[关键] FusionNPC: {gameObject.name} 被重新激活");
        }
        
        // 检查NetworkObject状态（但不要因为Object无效就跳过，因为可能是场景重新注册导致的临时状态）
        if (Object != null && !Object.IsValid)
        {
            // 只在第一次检查时记录，避免重复日志
            FileLogger.Log($"[关键] FusionNPC: {gameObject.name} NetworkObject无效，但仍尝试启用渲染器");
            // 不return，继续尝试启用渲染器
        }
        
        // 获取所有渲染器（包括禁用的对象）
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        int totalRenderers = renderers.Length;
        int enabledCount = 0;
        int disabledCount = 0;
        
        // 如果找不到渲染器，尝试强制激活所有子对象后再查找
        if (totalRenderers == 0)
        {
            FileLogger.Log($"[关键] FusionNPC: {gameObject.name} 未找到渲染器，尝试强制激活所有子对象 - 子对象数: {transform.childCount}, Object.IsValid: {Object?.IsValid}");
            
            // 强制激活所有子对象（包括深层子对象）
            int activatedCount = 0;
            foreach (Transform child in transform)
            {
                if (child != null)
                {
                    if (!child.gameObject.activeSelf)
                    {
                        child.gameObject.SetActive(true);
                        activatedCount++;
                    }
                    
                    // 递归激活所有深层子对象
                    Transform[] allChildren = child.GetComponentsInChildren<Transform>(true);
                    foreach (Transform grandChild in allChildren)
                    {
                        if (grandChild != null && !grandChild.gameObject.activeSelf)
                        {
                            grandChild.gameObject.SetActive(true);
                            activatedCount++;
                        }
                    }
                }
            }
            
            if (activatedCount > 0)
            {
                FileLogger.Log($"[关键] FusionNPC: {gameObject.name} 激活了 {activatedCount} 个子对象");
            }
            
            // 等待一帧，让Unity更新GameObject状态（场景重新注册后可能需要时间）
            // 注意：这里不能使用yield，因为这不是协程，所以直接再次查找
            // 如果还是找不到，说明可能是场景重新注册导致的，会在DelayedRendererCheck中处理
            
            // 再次查找渲染器
            renderers = GetComponentsInChildren<Renderer>(true);
            totalRenderers = renderers.Length;
            
            if (totalRenderers == 0)
            {
                // 场景重新注册后，渲染器可能暂时找不到，这是正常的
                // 会在DelayedRendererCheck中再次尝试
                FileLogger.Log($"[关键] FusionNPC: {gameObject.name} 暂时找不到渲染器（可能是场景重新注册导致）- GameObject激活: {gameObject.activeSelf}, Transform子对象数: {transform.childCount}, Object.IsValid: {Object?.IsValid}");
                // 不return，继续执行，让后续的DelayedRendererCheck处理
                return;
            }
            else
            {
                FileLogger.Log($"[关键] FusionNPC: {gameObject.name} 强制激活后找到 {totalRenderers} 个渲染器");
            }
        }
        
        foreach (var renderer in renderers)
        {
            if (renderer != null)
            {
                if (renderer.enabled)
                {
                    enabledCount++;
                }
                else
                {
                    renderer.enabled = true;
                    disabledCount++;
                    enabledCount++;
                }
            }
        }
        
        // 确保所有子对象都是激活的
        foreach (Transform child in transform)
        {
            if (child != null && !child.gameObject.activeSelf)
            {
                child.gameObject.SetActive(true);
            }
            
            // 确保子对象的渲染器也启用
            Renderer[] childRenderers = child.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in childRenderers)
            {
                if (renderer != null && !renderer.enabled)
                {
                    renderer.enabled = true;
                    disabledCount++;
                }
            }
        }
        
        // 只在有问题或首次检查时记录日志
        if (disabledCount > 0 || totalRenderers == 0)
        {
            FileLogger.Log($"[关键] FusionNPC: {gameObject.name} 渲染器检查 - 总数: {totalRenderers}, 已启用: {enabledCount}, 新启用: {disabledCount}");
        }
    }

    /// <summary>
    /// 延迟检查渲染器（防止其他代码在Spawned之后禁用渲染器）
    /// </summary>
    IEnumerator DelayedRendererCheck()
    {
        string npcName = gameObject.name; // 保存名称，防止GameObject被销毁后无法访问
        
        // 等待几帧，确保所有初始化完成
        yield return new WaitForSeconds(0.1f);
        
        // 检查GameObject是否仍然有效
        if (gameObject == null || !gameObject)
        {
            FileLogger.Log($"[关键] FusionNPC: DelayedRendererCheck(0.1s) - {npcName} GameObject无效");
            yield break;
        }
        
        // 再次检查并启用所有渲染器
        EnableAllRenderers();
        
        // 再等待一段时间后再次检查
        yield return new WaitForSeconds(0.5f);
        
        // 再次检查GameObject是否仍然有效
        if (gameObject == null || !gameObject)
        {
            FileLogger.Log($"[关键] FusionNPC: DelayedRendererCheck(0.6s) - {npcName} GameObject无效");
            yield break;
        }
        
        EnableAllRenderers();
        
        // 场景加载完成后再次检查（等待更长时间，确保场景重新注册完成）
        yield return new WaitForSeconds(1.0f);
        
        if (gameObject == null || !gameObject)
        {
            FileLogger.Log($"[关键] FusionNPC: DelayedRendererCheck(1.6s) - {npcName} GameObject无效（场景重新注册后可能被销毁）");
            yield break;
        }
        
        // 场景重新注册后，GameObject可能被重置，需要重新查找渲染器
        // 先强制激活所有子对象，然后等待一帧让Unity更新
        FileLogger.Log($"[关键] FusionNPC: DelayedRendererCheck(1.6s) - {npcName} 场景重新注册后检查渲染器");
        
        // 强制激活所有子对象
        foreach (Transform child in transform)
        {
            if (child != null && !child.gameObject.activeSelf)
            {
                child.gameObject.SetActive(true);
            }
            // 递归激活所有深层子对象
            Transform[] allChildren = child.GetComponentsInChildren<Transform>(true);
            foreach (Transform grandChild in allChildren)
            {
                if (grandChild != null && !grandChild.gameObject.activeSelf)
                {
                    grandChild.gameObject.SetActive(true);
                }
            }
        }
        
        // 等待多帧，让Unity完全更新GameObject状态（场景重新注册后可能需要更多时间）
        yield return null;
        yield return null;
        yield return null;
        
        // 再次强制激活所有子对象（确保没有遗漏）
        int reactivatedCount = 0;
        foreach (Transform child in transform)
        {
            if (child != null)
            {
                if (!child.gameObject.activeSelf)
                {
                    child.gameObject.SetActive(true);
                    reactivatedCount++;
                }
                // 递归激活所有深层子对象
                Transform[] allChildren = child.GetComponentsInChildren<Transform>(true);
                foreach (Transform grandChild in allChildren)
                {
                    if (grandChild != null && !grandChild.gameObject.activeSelf)
                    {
                        grandChild.gameObject.SetActive(true);
                        reactivatedCount++;
                    }
                }
            }
        }
        
        if (reactivatedCount > 0)
        {
            FileLogger.Log($"[关键] FusionNPC: {npcName} 场景重新注册后重新激活了 {reactivatedCount} 个子对象");
        }
        
        // 再等待一帧
        yield return null;
        
        // 现在再次尝试启用渲染器
        FileLogger.Log($"[关键] FusionNPC: {npcName} 场景重新注册后最终检查渲染器");
        EnableAllRenderers();
        
        // 最后验证：检查是否找到了渲染器
        Renderer[] finalRenderers = GetComponentsInChildren<Renderer>(true);
        if (finalRenderers.Length == 0)
        {
            FileLogger.Log($"[严重警告] FusionNPC: {npcName} 场景重新注册后仍然找不到渲染器！尝试通过名称重新查找GameObject");
            
            // 尝试通过名称直接查找GameObject（场景重新注册可能导致GameObject引用失效）
            GameObject foundObj = GameObject.Find(npcName);
            if (foundObj != null)
            {
                if (foundObj != gameObject)
                {
                    FileLogger.Log($"[关键] FusionNPC: 通过名称找到另一个GameObject: {foundObj.name}, 可能是场景重新注册导致的重复");
                }
                else
                {
                    // 是同一个对象，但GetComponentsInChildren找不到渲染器
                    // 尝试强制刷新：先禁用再启用
                    FileLogger.Log($"[关键] FusionNPC: {npcName} 尝试强制刷新GameObject状态");
                    bool wasActive = gameObject.activeSelf;
                    gameObject.SetActive(false);
                    yield return null;
                    gameObject.SetActive(true);
                    yield return null;
                    
                    // 再次查找渲染器
                    finalRenderers = GetComponentsInChildren<Renderer>(true);
                    if (finalRenderers.Length > 0)
                    {
                        FileLogger.Log($"[关键] FusionNPC: {npcName} 强制刷新后找到 {finalRenderers.Length} 个渲染器");
                        // 启用所有渲染器
                        foreach (var renderer in finalRenderers)
                        {
                            if (renderer != null && !renderer.enabled)
                            {
                                renderer.enabled = true;
                            }
                        }
                    }
                    else
                    {
                        FileLogger.Log($"[严重警告] FusionNPC: {npcName} 强制刷新后仍然找不到渲染器！尝试通过FindObjectsOfType重新查找");
                        
                        // 最后尝试：通过FindObjectsOfType重新查找FusionNPC
                        FusionNPC[] allNPCs = FindObjectsOfType<FusionNPC>(true);
                        foreach (var npc in allNPCs)
                        {
                            if (npc != null && npc.gameObject != null && npc.gameObject.name == npcName)
                            {
                                FileLogger.Log($"[关键] FusionNPC: 通过FindObjectsOfType找到 {npcName}，尝试重新获取渲染器");
                                // 重新获取渲染器
                                Renderer[] npcRenderers = npc.GetComponentsInChildren<Renderer>(true);
                                if (npcRenderers.Length > 0)
                                {
                                    FileLogger.Log($"[关键] FusionNPC: {npcName} 通过FindObjectsOfType找到 {npcRenderers.Length} 个渲染器");
                                    // 启用所有渲染器
                                    foreach (var renderer in npcRenderers)
                                    {
                                        if (renderer != null && !renderer.enabled)
                                        {
                                            renderer.enabled = true;
                                        }
                                    }
                                }
                                else
                                {
                                    FileLogger.Log($"[严重警告] FusionNPC: {npcName} 通过FindObjectsOfType找到对象，但仍然找不到渲染器！");
                                }
                                break;
                            }
                        }
                    }
                }
            }
            else
            {
                FileLogger.Log($"[严重警告] FusionNPC: {npcName} 通过名称也找不到GameObject！尝试通过FindObjectsOfType查找");
                
                // 最后尝试：通过FindObjectsOfType重新查找FusionNPC
                FusionNPC[] allNPCs = FindObjectsOfType<FusionNPC>(true);
                foreach (var npc in allNPCs)
                {
                    if (npc != null && npc.gameObject != null && npc.gameObject.name == npcName)
                    {
                        FileLogger.Log($"[关键] FusionNPC: 通过FindObjectsOfType找到 {npcName}，尝试重新获取渲染器");
                        // 重新获取渲染器
                        Renderer[] npcRenderers = npc.GetComponentsInChildren<Renderer>(true);
                        if (npcRenderers.Length > 0)
                        {
                            FileLogger.Log($"[关键] FusionNPC: {npcName} 通过FindObjectsOfType找到 {npcRenderers.Length} 个渲染器");
                            // 启用所有渲染器
                            foreach (var renderer in npcRenderers)
                            {
                                if (renderer != null && !renderer.enabled)
                                {
                                    renderer.enabled = true;
                                }
                            }
                        }
                        else
                        {
                            FileLogger.Log($"[严重警告] FusionNPC: {npcName} 通过FindObjectsOfType找到对象，但仍然找不到渲染器！");
                        }
                        break;
                    }
                }
            }
        }
        else
        {
            FileLogger.Log($"[关键] FusionNPC: {npcName} 场景重新注册后最终找到 {finalRenderers.Length} 个渲染器");
        }
    }

    /// <summary>
    /// 设置控制状态（服务器调用）
    /// </summary>
    public void SetControlled(bool controlled, float horizontal, float vertical, bool running, bool jump, float speedBonus)
    {
        if (!Object.HasStateAuthority) return;

        IsControlled = controlled;
        ControlHorizontal = horizontal;
        ControlVertical = vertical;
        ControlRunning = running;
        ControlJump = jump;
        ControlSpeedBonus = speedBonus;

        if (controlled)
        {
            currentState = NPCState.Controlled;
        }
        else
        {
            currentState = NPCState.Wandering;
            SetNewWanderTarget();
        }
    }

    /// <summary>
    /// 重置控制状态
    /// </summary>
    public void ResetControl()
    {
        if (!Object.HasStateAuthority) return;

        IsControlled = false;
        ControlHorizontal = 0f;
        ControlVertical = 0f;
        ControlRunning = false;
        ControlJump = false;
        currentState = NPCState.Wandering;
        SetNewWanderTarget();
    }
}
}