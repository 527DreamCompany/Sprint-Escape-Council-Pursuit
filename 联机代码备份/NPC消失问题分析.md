# NPC消失问题分析

## 问题描述
进入游戏后，所有NPC都消失了，学生会玩家无法控制NPC。

## 可能的原因

### 1. FusionNPC.Spawned() 过度过滤
`FusionNPC.cs` 的 `Spawned()` 方法中有严格的过滤逻辑，可能会误删NPC：

**过滤条件：**
1. 必须是根对象或只有一层父对象
2. 必须有 CharacterController
3. 不能是玩家对象（Tag="Player" 或 有PlayerController）
4. 必须有 NPCController 或 Tag="NPC"，或者名称包含"npc"/"Student Union"

**问题：**
- 如果 "Student Union 1-4" 这些NPC：
  - 没有 NPCController 组件
  - 没有 Tag="NPC"
  - 名称不包含"Student Union"（大小写问题？）
  
  就会被 `Object.Runner.Despawn(Object)` 删除！

### 2. GameSceneSpawner 注册过滤
`GameSceneSpawner.cs` 在注册场景对象时也有过滤逻辑，可能没有正确注册NPC。

### 3. 网络同步问题
NPC可能被注册了，但在网络同步时出现问题，导致客户端看不到。

## 检查建议

1. **检查NPC对象配置：**
   - "Student Union 1-4" 是否有 CharacterController？
   - 是否有 NPCController 组件？
   - Tag 是否设置为 "NPC"？
   - 名称是否完全匹配（包括大小写）？

2. **检查日志：**
   - 查看 FileLogger 日志，看是否有 "FusionNPC: ... 销毁" 的日志
   - 查看是否有 "GameSceneSpawner: 接受有效NetworkObject" 的日志

3. **临时修复方案：**
   - 在 FusionNPC.Spawned() 中，对于名称包含 "Student Union" 的NPC，放宽过滤条件
   - 确保这些NPC不会被误删

## 建议的修复

在 `FusionNPC.Spawned()` 中，对于 "Student Union" NPC，应该：
1. 即使没有 NPCController，也保留
2. 即使没有 Tag="NPC"，也保留
3. 只要名称包含 "Student Union"（不区分大小写），就保留
