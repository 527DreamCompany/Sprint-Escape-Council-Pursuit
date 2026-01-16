using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// 背景动画控制器 - 在背景上创建移动的元素和彩色线条
/// </summary>
public class BackgroundAnimator : MonoBehaviour
{
    [Header("粒子动画设置")]
    public int particleCount = 20; // 移动元素数量
    public float moveSpeed = 50f; // 移动速度
    public float spawnRadius = 2000f; // 生成半径
    
    [Header("线条设置")]
    public int lineCount = 15; // 线条数量
    public float lineSpeed = 80f; // 线条移动速度
    public float lineThickness = 4f; // 线条粗细
    
    [Header("跑酷元素设置")]
    public bool enableParkourElements = true; // 启用跑酷元素
    public int coinCount = 8; // 金币数量
    public int obstacleCount = 5; // 障碍物数量
    
    [Header("元素设置")]
    public Sprite[] particleSprites; // 可选的自定义精灵
    public Color[] particleColors; // 元素颜色数组
    
    private List<GameObject> particles = new List<GameObject>();
    private List<GameObject> lines = new List<GameObject>();
    private List<GameObject> coins = new List<GameObject>();
    private List<GameObject> obstacles = new List<GameObject>();
    private RectTransform canvasRect;
    
    void Start()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            canvasRect = canvas.GetComponent<RectTransform>();
        }
        
        // 如果没有指定颜色，使用默认的鲜艳颜色
        if (particleColors == null || particleColors.Length == 0)
        {
            particleColors = new Color[]
            {
                new Color(1f, 0.8f, 0.2f), // 金黄色
                new Color(1f, 0.5f, 0.2f), // 橙红色
                new Color(0.9f, 0.3f, 0.3f), // 粉红色
                new Color(0.8f, 0.2f, 0.8f), // 紫色
                new Color(0.3f, 0.8f, 1f), // 天蓝色
                new Color(0.2f, 0.9f, 0.4f), // 绿色
            };
        }
        
        CreateParticles();
        CreateLines();
        
        if (enableParkourElements)
        {
            CreateParkourElements();
        }
    }
    
    void CreateParticles()
    {
        for (int i = 0; i < particleCount; i++)
        {
            GameObject particle = CreateParticle("Particle_" + i);
            particles.Add(particle);
        }
    }
    
    GameObject CreateParticle(string name)
    {
        GameObject particle = new GameObject(name);
        particle.transform.SetParent(transform, false);
        
        Image image = particle.AddComponent<Image>();
        
        // 随机选择颜色
        Color randomColor = particleColors[Random.Range(0, particleColors.Length)];
        image.color = new Color(randomColor.r, randomColor.g, randomColor.b, 0.5f); // 半透明
        
        RectTransform rect = particle.GetComponent<RectTransform>();
        
        // 随机大小
        float size = Random.Range(30f, 80f);
        rect.sizeDelta = new Vector2(size, size);
        
        // 随机位置（在屏幕外开始）
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float distance = spawnRadius;
        rect.anchoredPosition = new Vector2(
            Mathf.Cos(angle) * distance,
            Mathf.Sin(angle) * distance
        );
        
        // 创建圆形纹理
        Texture2D texture = new Texture2D(64, 64);
        Color[] colors = new Color[64 * 64];
        float centerX = 32f;
        float centerY = 32f;
        float radius = 30f;
        
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(centerX, centerY));
                float alpha = 1f - Mathf.Clamp01((dist - radius + 10f) / 10f);
                colors[y * 64 + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(colors);
        texture.Apply();
        
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
        image.sprite = sprite;
        
        return particle;
    }
    
    void CreateLines()
    {
        for (int i = 0; i < lineCount; i++)
        {
            GameObject line = new GameObject("Line_" + i);
            line.transform.SetParent(transform, false);
            
            Image image = line.AddComponent<Image>();
            
            // 随机选择鲜艳的颜色
            Color lineColor = particleColors[Random.Range(0, particleColors.Length)];
            image.color = new Color(lineColor.r, lineColor.g, lineColor.b, 0.4f);
            
            RectTransform rect = line.GetComponent<RectTransform>();
            
            // 随机方向：水平或垂直
            bool isHorizontal = Random.Range(0, 2) == 0;
            
            if (isHorizontal)
            {
                // 水平线条
                rect.sizeDelta = new Vector2(Random.Range(200f, 400f), lineThickness);
                rect.anchoredPosition = new Vector2(
                    Random.Range(-1000f, 1000f),
                    Random.Range(-600f, 600f)
                );
            }
            else
            {
                // 垂直线条
                rect.sizeDelta = new Vector2(lineThickness, Random.Range(200f, 400f));
                rect.anchoredPosition = new Vector2(
                    Random.Range(-1000f, 1000f),
                    Random.Range(-600f, 600f)
                );
            }
            
            // 随机旋转角度
            rect.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            
            lines.Add(line);
        }
    }
    
    void CreateParkourElements()
    {
        // 创建金币
        for (int i = 0; i < coinCount; i++)
        {
            GameObject coin = CreateCoin("Coin_" + i);
            coins.Add(coin);
        }
        
        // 创建障碍物
        for (int i = 0; i < obstacleCount; i++)
        {
            GameObject obstacle = CreateObstacle("Obstacle_" + i);
            obstacles.Add(obstacle);
        }
    }
    
    GameObject CreateCoin(string name)
    {
        GameObject coin = new GameObject(name);
        coin.transform.SetParent(transform, false);
        
        Image image = coin.AddComponent<Image>();
        image.color = new Color(1f, 0.8f, 0.2f, 0.7f); // 金黄色
        
        RectTransform rect = coin.GetComponent<RectTransform>();
        float size = Random.Range(40f, 60f);
        rect.sizeDelta = new Vector2(size, size);
        
        // 随机位置
        rect.anchoredPosition = new Vector2(
            Random.Range(-800f, 800f),
            Random.Range(-500f, 500f)
        );
        
        // 创建圆形金币纹理
        Texture2D texture = new Texture2D(64, 64);
        Color[] colors = new Color[64 * 64];
        float centerX = 32f;
        float centerY = 32f;
        float radius = 28f;
        
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(centerX, centerY));
                float alpha = 1f - Mathf.Clamp01((dist - radius + 8f) / 8f);
                colors[y * 64 + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(colors);
        texture.Apply();
        
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
        image.sprite = sprite;
        
        return coin;
    }
    
    GameObject CreateObstacle(string name)
    {
        GameObject obstacle = new GameObject(name);
        obstacle.transform.SetParent(transform, false);
        
        Image image = obstacle.AddComponent<Image>();
        image.color = new Color(0.6f, 0.2f, 0.2f, 0.6f); // 深红色
        
        RectTransform rect = obstacle.GetComponent<RectTransform>();
        
        // 随机形状：方形或矩形
        bool isSquare = Random.Range(0, 2) == 0;
        if (isSquare)
        {
            float size = Random.Range(50f, 80f);
            rect.sizeDelta = new Vector2(size, size);
        }
        else
        {
            rect.sizeDelta = new Vector2(
                Random.Range(60f, 100f),
                Random.Range(40f, 60f)
            );
        }
        
        // 随机位置
        rect.anchoredPosition = new Vector2(
            Random.Range(-800f, 800f),
            Random.Range(-500f, 500f)
        );
        
        // 随机旋转
        rect.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        
        return obstacle;
    }
    
    void Update()
    {
        if (canvasRect == null) return;
        
        Vector2 screenCenter = Vector2.zero;
        float screenRadius = Mathf.Max(canvasRect.rect.width, canvasRect.rect.height) * 0.7f;
        
        // 更新粒子
        foreach (GameObject particle in particles)
        {
            if (particle == null) continue;
            
            RectTransform rect = particle.GetComponent<RectTransform>();
            Vector2 direction = (screenCenter - rect.anchoredPosition).normalized;
            
            rect.anchoredPosition += direction * moveSpeed * Time.deltaTime;
            rect.Rotate(0, 0, 30f * Time.deltaTime);
            
            float distanceFromCenter = Vector2.Distance(rect.anchoredPosition, screenCenter);
            if (distanceFromCenter < 100f)
            {
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                rect.anchoredPosition = new Vector2(
                    Mathf.Cos(angle) * spawnRadius,
                    Mathf.Sin(angle) * spawnRadius
                );
            }
        }
        
        // 更新线条（移动和旋转）
        foreach (GameObject line in lines)
        {
            if (line == null) continue;
            
            RectTransform rect = line.GetComponent<RectTransform>();
            
            // 移动线条
            rect.anchoredPosition += new Vector2(lineSpeed * Time.deltaTime, 0);
            rect.Rotate(0, 0, 20f * Time.deltaTime);
            
            // 如果移出屏幕，重新定位
            if (rect.anchoredPosition.x > 1200f)
            {
                rect.anchoredPosition = new Vector2(-1200f, Random.Range(-600f, 600f));
            }
        }
        
        // 更新金币（旋转和轻微移动）
        foreach (GameObject coin in coins)
        {
            if (coin == null) continue;
            
            RectTransform rect = coin.GetComponent<RectTransform>();
            rect.Rotate(0, 0, 90f * Time.deltaTime); // 旋转
            
            // 轻微上下浮动
            float floatOffset = Mathf.Sin(Time.time * 2f + rect.GetInstanceID()) * 5f;
            Vector2 basePos = rect.anchoredPosition;
            rect.anchoredPosition = new Vector2(basePos.x, basePos.y + floatOffset);
        }
        
        // 更新障碍物（缓慢移动）
        foreach (GameObject obstacle in obstacles)
        {
            if (obstacle == null) continue;
            
            RectTransform rect = obstacle.GetComponent<RectTransform>();
            
            // 向左移动（模拟跑酷效果）
            rect.anchoredPosition += new Vector2(-30f * Time.deltaTime, 0);
            
            // 如果移出屏幕左侧，重新定位到右侧
            if (rect.anchoredPosition.x < -1200f)
            {
                rect.anchoredPosition = new Vector2(1200f, Random.Range(-500f, 500f));
            }
        }
    }
}
