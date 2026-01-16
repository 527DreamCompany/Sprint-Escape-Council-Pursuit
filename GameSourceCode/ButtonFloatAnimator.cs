using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 按钮浮动动画 - 让按钮上下浮动
/// </summary>
public class ButtonFloatAnimator : MonoBehaviour
{
    [Header("浮动设置")]
    public float floatSpeed = 2f; // 浮动速度
    public float floatAmount = 10f; // 浮动幅度（像素）
    public float delay = 0f; // 延迟时间（用于错开不同按钮的动画）
    
    private Vector2 startPosition;
    private RectTransform rectTransform;
    private float time;
    
    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            startPosition = rectTransform.anchoredPosition;
        }
        time = delay;
    }
    
    void Update()
    {
        if (rectTransform == null) return;
        
        time += Time.deltaTime;
        
        // 使用sin函数创建平滑的上下浮动效果
        float offset = Mathf.Sin(time * floatSpeed) * floatAmount;
        rectTransform.anchoredPosition = startPosition + new Vector2(0, offset);
    }
}

