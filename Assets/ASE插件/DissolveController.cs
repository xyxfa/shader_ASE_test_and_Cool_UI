using UnityEngine;

public class DissolveController : MonoBehaviour
{
    // �� Inspector �����������Ҫ�ܽ�Ч��������� Renderer ���
    public Renderer targetRenderer;

    public string dissolveProperty = "_aa";

    // �ܽ��ٶȣ�ÿ���ܽ�ֵ���ӵ���
    public float dissolveSpeed = 1f;

    // ��ǰ�ܽ�ֵ��0 ��ʾ��ȫ��ʾ��1 ��ʾ��ȫ�ܽ⣩
    private float dissolveValue = 0f;

    // �Ƿ����ڽ����ܽ⶯��
    private bool isDissolving = false;

    // ����ʱʵ�����Ĳ��ʣ�����ֱ���޸�ԭʼ������Դ��
    private Material runtimeMat;

    void Start()
    {
        // �� Renderer ��ȡ���ʲ�ʵ��������ֹ�޸���Ŀ��Դ����
        runtimeMat = targetRenderer.material;
    }

    void Update()
    {
        // ����Ұ��� E ��ʱ����ʼ�ܽ����
        if (Input.GetKeyDown(KeyCode.P))
        {
            // ����ȫ��ʾ״̬��ʼ
            dissolveValue = 0f;

            // ������ Shader ���ܽ���������Ϊ 0����ʼֵ��
            runtimeMat.SetFloat(dissolveProperty, dissolveValue);

            // ��ǽ����ܽ�״̬���ں����� Update �г�������
            isDissolving = true;
        }

        // �����ǰ�����ܽ�״̬
        if (isDissolving)
        {
            // ���ٶȵ����ܽ�ֵ������ Time.deltaTime ʹ����֡���޹�
            dissolveValue += Time.deltaTime * dissolveSpeed;

            // ���ܽ�ֵ������ 0~1 ֮�䣬��ֹ���
            dissolveValue = Mathf.Clamp01(dissolveValue);

            // �����µ��ܽ�ֵ�������ʵ� Shader ���ԣ�ʵ��ʵʱ�ܽ�Ч��
            runtimeMat.SetFloat(dissolveProperty, dissolveValue);

            // ����ܽ�ֵ�ﵽ 1����ȫ�ܽ⣩�������ܽ����
            if (dissolveValue >= 1f)
                isDissolving = false;
        }
    }
}
