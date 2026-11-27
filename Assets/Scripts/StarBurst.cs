using UnityEngine;

// 정답일 때 입체 위로 톡톡 튀어나오는 귀여운 별
public class StarBurst : MonoBehaviour
{
    static readonly Color[] colors =
    {
        new Color(1f, 0.85f, 0.3f),
        new Color(1f, 0.6f, 0.7f),
        new Color(0.6f, 0.85f, 1f),
        new Color(0.7f, 0.95f, 0.6f),
    };
    static Mesh starMesh;

    Vector3 velocity;
    Vector3 spin;
    float life;
    float age;
    float size;

    // position: 입체 꼭대기, spread: 입체 반지름 정도
    public static void Spawn(Vector3 position, float spread, Material baseMaterial, int count = 14)
    {
        if (starMesh == null) starMesh = CreateStarMesh();
        Sfx.Play("star", 0.7f);
        float size = Mathf.Clamp(spread * 0.35f, 0.015f, 0.04f);

        for (int i = 0; i < count; i++)
        {
            GameObject star = new GameObject("Star");
            star.transform.position = position;
            star.transform.rotation = Random.rotation;
            star.AddComponent<MeshFilter>().sharedMesh = starMesh;
            Material mat = baseMaterial != null ? new Material(baseMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = colors[i % colors.Length];
            star.AddComponent<MeshRenderer>().material = mat;

            StarBurst s = star.AddComponent<StarBurst>();
            // 위쪽으로 퍼지며 튀어 오름
            Vector2 dir = Random.insideUnitCircle.normalized;
            s.velocity = new Vector3(dir.x, 0f, dir.y) * Random.Range(0.25f, 0.5f) + Vector3.up * Random.Range(0.6f, 0.9f);
            s.spin = Random.insideUnitSphere * 540f;
            s.life = Random.Range(0.9f, 1.3f);
            s.size = size;
            star.transform.localScale = Vector3.zero;
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life)
        {
            Destroy(GetComponent<MeshRenderer>().material);
            Destroy(gameObject);
            return;
        }

        velocity += Vector3.down * 1.6f * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        transform.Rotate(spin * Time.deltaTime);

        // 톡 커졌다가 사라질 때 작아짐
        float t = age / life;
        float s = t < 0.15f ? t / 0.15f : 1f - Mathf.Pow((t - 0.15f) / 0.85f, 2f);
        transform.localScale = Vector3.one * size * s;
    }

    // 뾰족한 꼭짓점 5개짜리 납작한 별 (양면)
    static Mesh CreateStarMesh()
    {
        Vector3[] vertices = new Vector3[11 * 2];
        for (int side = 0; side < 2; side++)
        {
            int o = side * 11;
            vertices[o] = Vector3.zero;
            for (int i = 0; i < 10; i++)
            {
                float r = i % 2 == 0 ? 1f : 0.45f;
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                vertices[o + 1 + i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            }
        }

        int[] triangles = new int[10 * 3 * 2];
        int t = 0;
        for (int i = 0; i < 10; i++)
        {
            int a = 1 + i, b = 1 + (i + 1) % 10;
            triangles[t++] = 0; triangles[t++] = b; triangles[t++] = a;
            triangles[t++] = 11; triangles[t++] = 11 + a; triangles[t++] = 11 + b;
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        return mesh;
    }
}
