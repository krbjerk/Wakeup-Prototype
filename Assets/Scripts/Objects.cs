using System;
using System.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.UI;

public class Entities : MonoBehaviour
{
    [System.Serializable]

    public class Entity
    {
        public enum ObjectType{Box, Ladder, Enemy};
        public ObjectType Type;
        public int MaxHealth;
        public int Health;
        public float Weight;
    }
    public Entity Instance;
    [Range(0f, 1f)] public float SliderminBreakAmount = 1;
    [Range(0f, 1f)] public float SlidermaxBreakAmount = 1;
    [Range(0f, 1f)] public float SliderdisappearChance = 0.5f;

    public float explosionForce = 5f;
    public float explosionRadius = 2f;
    public Transform DestroyEffectOrigin;
    public ParticleSystem DestroyEffect;
    public AudioSource DestroySoundSource;
    public AudioClip DestroySound;

    private bool isDestroyed;

    [SerializeField] private CanvasGroup HPCanvasGroup;
    [SerializeField] private Slider HPSlider;

    public void Start()
    {
        HPSlider.value = (float)Instance.Health/(float)Instance.MaxHealth;
        SetHPBarVisible(false);
    }

    public void TakeDamage(int Damage, Vector3 Direction)
    {
        if (isDestroyed) return;

        Instance.Health -= Damage;
        HPSlider.value = (float)Instance.Health/(float)Instance.MaxHealth;
        if (Instance.Health <= Instance.MaxHealth/2 && Instance.Type == Entity.ObjectType.Box)
        {
            DestroyObject(Direction, 0.25f, 0.25f, 0.5f);
        }

        if (Instance.Health <= 0)
        {
            HPSlider.gameObject.SetActive(false);
            DestroyObject(Direction, SliderminBreakAmount, SlidermaxBreakAmount, SliderdisappearChance);
        }
    }

    public void DestroyObject(Vector3 Direction, float minBreakAmount, float maxBreakAmount, float disappearChance)
    {
        if (isDestroyed) return;
        isDestroyed = true;

        Vector3 explosionCenter = transform.position;

        List<MeshRenderer> pieces = new List<MeshRenderer>(GetComponentsInChildren<MeshRenderer>());
        pieces.RemoveAll(p => p.transform == transform);

        // Shuffle so the exploded pieces are random
        for (int i = pieces.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (pieces[i], pieces[j]) = (pieces[j], pieces[i]);
        }

        float amount = UnityEngine.Random.Range(minBreakAmount, maxBreakAmount);
        int breakCount = Mathf.Clamp(Mathf.CeilToInt(pieces.Count * amount), 0, pieces.Count);

        // Detach exploding pieces, keep the others on the root
        for (int i = 0; i < pieces.Count; i++)
            pieces[i].transform.SetParent(i < breakCount ? null : transform);

        // Turn off colliders that covered the whole object


        for (int i = 0; i < pieces.Count; i++)
        {
            Transform child = pieces[i].transform;
            bool explodes = i < breakCount;

            if (explodes && UnityEngine.Random.value < disappearChance)
            {
                Destroy(child.gameObject);
                continue;
            }
            if (child.CompareTag("Glass"))
            {
                Destroy(child.gameObject);
                continue;
            }

            SetupCollider(child);
            if (!explodes) continue;

            if (!child.TryGetComponent(out Rigidbody rb))
                rb = child.gameObject.AddComponent<Rigidbody>();

            rb.isKinematic = false;
            rb.mass = Instance.Weight;
            rb.AddExplosionForce(explosionForce * 2, explosionCenter,
                explosionRadius * 50, 0.2f, ForceMode.Impulse);
        }
        if (DestroyEffect != null)
        {
            Vector3 effectPosition = DestroyEffectOrigin != null
                ? DestroyEffectOrigin.position
                : explosionCenter;

            ParticleSystem effect = Instantiate(DestroyEffect, effectPosition, DestroyEffect.transform.rotation);
            effect.gameObject.SetActive(true);
            effect.Play();

            // Clean up after the effect has finished
            ParticleSystem.MainModule main = effect.main;
            Destroy(effect.gameObject, main.duration + main.startLifetime.constantMax);
        }

        PlayDestroySound(explosionCenter);

        if (breakCount == pieces.Count)
        {
            Destroy(gameObject);
        }
        else
        {
            isDestroyed = false; 
        }
    }

    void SetupCollider(Transform child)
    {
        if (!child.TryGetComponent(out Collider col))
        {
            if (HasNegativeScale(child))
                child.gameObject.AddComponent<MeshCollider>().convex = true;
            else
                child.gameObject.AddComponent<BoxCollider>();
        }
        else if (col is MeshCollider meshCol)
        {
            meshCol.convex = true;
        }
    }
    bool HasNegativeScale(Transform t)
    {
        return t.lossyScale.x < 0 || t.lossyScale.y < 0 || t.lossyScale.z < 0;
    }
    void PlayDestroySound(Vector3 position)
    {
        if (DestroySound == null)
        {
            Debug.LogWarning("DestroySound is not assigned on " + name, this);
            return;
        }

        GameObject soundObject = new GameObject("DestroySound");
        soundObject.transform.position = position;
        AudioSource source = soundObject.AddComponent<AudioSource>();

        if (DestroySoundSource != null)
        {
            source.outputAudioMixerGroup = DestroySoundSource.outputAudioMixerGroup;
            source.volume = DestroySoundSource.volume;
            source.pitch = DestroySoundSource.pitch;
            source.spatialBlend = DestroySoundSource.spatialBlend;
            source.rolloffMode = DestroySoundSource.rolloffMode;
            source.minDistance = DestroySoundSource.minDistance;
            source.maxDistance = DestroySoundSource.maxDistance;
        }

        source.PlayOneShot(DestroySound, 0.5f);

        // Clean up after the sound has finished
        Destroy(soundObject, DestroySound.length / Mathf.Max(0.1f, Mathf.Abs(source.pitch)) + 0.1f);
    }
    
    public void SetHPBarVisible(bool visible)
    {
        HPCanvasGroup.alpha = visible ? 1f : 0f;
        HPCanvasGroup.blocksRaycasts = visible;
    }

}