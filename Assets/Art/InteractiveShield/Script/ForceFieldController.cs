using UnityEngine;
using System.Collections.Generic;

public class ForceFieldController : MonoBehaviour
{
    public Material forceFieldMaterial;
    public float hitDuration = 2.0f; // 波动持续时间
    public float maxHitSize = 5.0f;  // 最大波动半径

    // 对应 Shader 中的数组长度 20
    private const int MAX_HITS = 20;
    
    // 存储当前的波动数据
    private class HitData
    {
        public Vector3 position;
        public float timer; // 当前时间
    }

    private List<HitData> activeHits = new List<HitData>();

    // Shader 属性 ID
    private int affectorAmountID;
    private int hitPositionID;
    private int hitSizeID;

    // 缓存数组用于传递给 Shader
    private Vector4[] hitPositionsArray = new Vector4[MAX_HITS];
    private float[] hitSizesArray = new float[MAX_HITS];

    void Start()
    {
        if (forceFieldMaterial == null)
        {
            Renderer rend = GetComponent<Renderer>();
            if (rend != null) forceFieldMaterial = rend.material;
        }

        // 获取 Shader 属性 ID
        affectorAmountID = Shader.PropertyToID("AffectorAmount");
        hitPositionID = Shader.PropertyToID("HitPosition");
        hitSizeID = Shader.PropertyToID("HitSize");
    }

    void Update()
    {
        // 1. 检测点击
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                if (hit.collider.gameObject == gameObject)
                {
                    AddHit(hit.point);
                }
            }
        }

        // 2. 更新所有波动
        UpdateHits();

        // 3. 将数据传给 Shader
        UpdateShader();
    }

    void AddHit(Vector3 pos)
    {
        if (activeHits.Count >= MAX_HITS)
        {
            // 如果超过20个，移除最早的一个
            activeHits.RemoveAt(0);
        }

        activeHits.Add(new HitData { position = pos, timer = 0f });
    }

    void UpdateHits()
    {
        for (int i = activeHits.Count - 1; i >= 0; i--)
        {
            activeHits[i].timer += Time.deltaTime;

            // 如果超过持续时间，移除
            if (activeHits[i].timer > hitDuration)
            {
                activeHits.RemoveAt(i);
            }
        }
    }

    void UpdateShader()
    {
        if (forceFieldMaterial == null) return;

        int count = activeHits.Count;

        // 填充数组
        for (int i = 0; i < MAX_HITS; i++)
        {
            if (i < count)
            {
                hitPositionsArray[i] = activeHits[i].position;
                // 根据时间计算当前大小 (0 -> maxHitSize)
                float progress = activeHits[i].timer / hitDuration;
                hitSizesArray[i] = Mathf.Lerp(0, maxHitSize, progress);
            }
            else
            {
                // 重置未使用的槽位
                hitPositionsArray[i] = Vector3.zero;
                hitSizesArray[i] = 0;
            }
        }

        // 设置 Shader 参数
        forceFieldMaterial.SetFloat(affectorAmountID, count);
        forceFieldMaterial.SetVectorArray(hitPositionID, hitPositionsArray);
        forceFieldMaterial.SetFloatArray(hitSizeID, hitSizesArray);
    }
}
