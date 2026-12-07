using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Lingkaran cahaya datar yang berputar & berdenyut; opsional memancarkan butir cahaya naik.</summary>
    public class GlowSpin : MonoBehaviour
    {
        public float size = 2f, speed = 25f;
        public Color rise = Color.clear;
        float a, emitT;

        void Update()
        {
            float dt = Time.deltaTime;
            a += speed * dt;
            transform.localRotation = Quaternion.Euler(0f, a, 0f);
            float p = 1f + Mathf.Sin(Time.time * 2.2f) * 0.06f;
            transform.localScale = Vector3.one * size * p;
            if (rise.a > 0f && CharFx.On && Particles.Ready)
            {
                emitT -= dt;
                if (emitT <= 0f)
                {
                    emitT = 0.09f;
                    var o = Random.insideUnitCircle * size * 0.4f;
                    Particles.Dot(transform.position + new Vector3(o.x, 0.05f, o.y), Vector3.up * Random.Range(0.5f, 1.2f), rise, 0.07f, 1.1f);
                }
            }
        }
    }
}
