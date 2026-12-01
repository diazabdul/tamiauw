using UnityEngine;

public class ParticleEffects : MonoBehaviour
{
    public void PlayFallEffect(Vector3 position)
    {
        CreateBurst(position, new Color(1f, 0.3f, 0.1f), 20, 2f);
    }

    public void PlayFinishEffect(Vector3 position)
    {
        CreateBurst(position, new Color(0f, 1f, 0.4f), 40, 3f);
        CreateBurst(position + Vector3.up * 0.5f, new Color(1f, 1f, 0.2f), 25, 2.5f);
    }

    void CreateBurst(Vector3 position, Color color, int count, float speed)
    {
        GameObject go = new GameObject("ParticleBurst");
        go.transform.position = position;
        var ps = go.AddComponent<ParticleSystem>();
        // ParticleSystem baru sudah Play (playOnAwake bawaan); duration tidak boleh diubah saat sedang berjalan.
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.5f;
        main.startLifetime = 0.8f;
        main.startSpeed = speed;
        main.startSize = 0.15f;
        main.startColor = color;
        main.maxParticles = count;
        main.loop = false;
        main.playOnAwake = false;
        main.gravityModifier = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(0f, count)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.3f;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        // "Sprites/Default" ada di daftar Always Included Shaders, jadi tidak ikut terbuang di build.
        // "Particles/Standard Unlit" tidak, dan Shader.Find-nya null di build sehingga new Material() melempar exception.
        // Warna partikel sudah dari startColor (vertex color), jadi tint material tidak perlu.
        renderer.material = new Material(Shader.Find("Sprites/Default"));

        ps.Play();
        Destroy(go, 2f);
    }
}
