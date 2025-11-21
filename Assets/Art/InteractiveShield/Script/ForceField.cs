using UnityEngine;

public class ForceField : MonoBehaviour
{
    private static readonly int HitPositionID = Shader.PropertyToID("HitPosition");
    private static readonly int HitSizeID = Shader.PropertyToID("HitSize");
    private static readonly int ParticleAmountID = Shader.PropertyToID("AffectorAmount");
    
    
   
    public int particleAmount = 5;

    public ParticleSystem particle;
    private ParticleSystem.Particle[] particles;
    private Color32[] colors;
    private Vector4[] positions;
    private float[] sizes;
    
    public float clicksPerSecond = 0.1f;
    private float clicksTime = 0.0f;

    //射线检测方法
    void DoRayCast()
    {
        RaycastHit hitInfo;
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

        if (Physics.Raycast(ray, out hitInfo, 1000))
        {
            if (hitInfo.transform.CompareTag("ForceField"))
            {
                particle.transform.position = hitInfo.point;
                particle.Emit(1);
            }
        }
    }
    
    void Start()
    {
        // 初始化数组
        particles = new ParticleSystem.Particle[particle.main.maxParticles];
    }

    void Update()
    {
        clicksTime += Time.deltaTime;
        
        // 点击检测
        if (Input.GetMouseButton(0))
        {
            if (clicksTime >= clicksPerSecond)
            {
                clicksTime = 0.0f;
                DoRayCast();
                //Debug.Log(transform.position);
            }
        }
        
        // 初始化数组
        positions = new Vector4[particleAmount];
        sizes = new float[particleAmount];
        
        // 获取当前活跃的粒子数量
        int numParticles = particle.GetParticles(particles);

        // 遍历所有活跃粒子
        for (int i = 0; i < numParticles; i++)
        {
            // 获取粒子位置（局部坐标系）
            positions[i] = particles[i].position;
            
            // 获取粒子大小（根据粒子系统的缩放模式）
            sizes[i] = particles[i].GetCurrentSize(particle);
            
            //Debug.Log($"粒子 {i}: 位置={positions[i]}, 大小={sizes[i]}");
        }
        Shader.SetGlobalVectorArray(HitPositionID, positions);
        Shader.SetGlobalFloatArray(HitSizeID, sizes);
        Shader.SetGlobalFloat(ParticleAmountID, particleAmount);
    }
}