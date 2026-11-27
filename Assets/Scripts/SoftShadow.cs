using UnityEngine;

// 책상 위 물체 밑에 까는 부드러운 그림자 (AR 물체가 떠 보이지 않고 책상에 놓인 것처럼)
// 가운데가 진하고 바깥으로 갈수록 투명해지는 원 텍스처를 코드로 만들어 바닥에 붙임
public class SoftShadow : MonoBehaviour
{
    static Texture2D texture;
    Transform target;          // 그림자를 만들 물체들의 부모
    Transform quad;

    public static SoftShadow Create(Transform parent, Transform target, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Quad);
        obj.name = "SoftShadow";
        Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(parent, false);
        obj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // 바닥에 눕힘
        Material mat = material != null ? new Material(material) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetTexture("_BaseMap", GetTexture());
        obj.GetComponent<MeshRenderer>().material = mat;
        obj.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        SoftShadow shadow = obj.AddComponent<SoftShadow>();
        shadow.target = target;
        shadow.quad = obj.transform;
        return shadow;
    }

    public void SetTarget(Transform t) { target = t; }

    void LateUpdate()
    {
        if (target == null || !target.gameObject.activeInHierarchy)
        {
            quad.localScale = Vector3.zero;
            return;
        }

        // 물체 전체를 감싸는 크기와 위치를 따라감
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);

        Transform parent = quad.parent;
        Vector3 center = parent.InverseTransformPoint(b.center);
        quad.localPosition = new Vector3(center.x, 0.001f, center.z);
        float width = Mathf.Max(b.size.x, b.size.z);
        float size = width * 1.35f / Mathf.Max(0.001f, parent.lossyScale.x);
        quad.localScale = new Vector3(size, size, 1f);

        // 납작하게 펼쳐진 종이는 그림자가 거의 없고, 입체로 서 있을수록 진해짐
        if (material == null) material = quad.GetComponent<MeshRenderer>().material;
        if (baseAlpha < 0f) baseAlpha = material.color.a;
        float standing = Mathf.Clamp01(b.size.y / Mathf.Max(0.001f, width * 0.5f));
        Color c = material.color;
        c.a = baseAlpha * Mathf.Lerp(0.2f, 1f, standing);
        material.color = c;
    }

    Material material;
    float baseAlpha = -1f;

    static Texture2D GetTexture()
    {
        if (texture != null) return texture;
        const int size = 64;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                float a = Mathf.Clamp01(1f - d);
                texture.SetPixel(x, y, new Color(0f, 0f, 0f, a * a));
            }
        }
        texture.Apply();
        return texture;
    }
}
