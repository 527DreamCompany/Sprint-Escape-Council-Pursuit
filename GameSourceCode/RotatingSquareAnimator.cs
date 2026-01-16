using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 旋转方块动画器 - 让方块围绕圆形旋转并改变透明度
/// </summary>
public class RotatingSquareAnimator : MonoBehaviour
{
    [Header("动画设置")]
    public float rotationSpeed = 30f; // 旋转速度（度/秒）
    public float radius = 200f; // 旋转半径
    public float initialAngle = 0f; // 初始角度（度）
    public float fadeSpeed = 2f; // 透明度变化速度
    
    private RectTransform rectTransform;
    private Image image;
    private float currentAngle; // 当前角度（度）
    private float timeElapsed = 0f; // 经过的时间
    
    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        image = GetComponent<Image>();
        
        // 设置初始角度
        currentAngle = initialAngle;
        
        // 设置初始位置
        UpdatePosition();
    }
    
    void Update()
    {
        // 更新角度
        currentAngle += rotationSpeed * Time.unscaledDeltaTime; // 使用unscaledDeltaTime，即使游戏暂停也能动画
        if (currentAngle >= 360f)
        {
            currentAngle -= 360f;
        }
        
        // 更新位置
        UpdatePosition();
        
        // 更新透明度（使用正弦波实现平滑的透明度变化）
        timeElapsed += Time.unscaledDeltaTime * fadeSpeed;
        float alpha = 0.4f + 0.4f * Mathf.Sin(timeElapsed); // 透明度在0.4到0.8之间变化
        if (image != null)
        {
            Color color = image.color;
            color.a = alpha;
            image.color = color;
        }
    }
    
    /// <summary>
    /// 根据当前角度更新位置
    /// </summary>
    void UpdatePosition()
    {
        if (rectTransform == null) return;
        
        float angleRad = currentAngle * Mathf.Deg2Rad;
        float x = Mathf.Cos(angleRad) * radius;
        float y = Mathf.Sin(angleRad) * radius;
        
        rectTransform.anchoredPosition = new Vector2(x, y);
    }
}

