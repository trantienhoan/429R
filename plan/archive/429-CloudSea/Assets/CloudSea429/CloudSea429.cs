using System.Collections.Generic;
using UnityEngine;

namespace Game.Rooms
{
    [DefaultExecutionOrder(500)]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class CloudSea429 : MonoBehaviour
    {
        public Renderer edge;
        public bool automatic = true;
        public bool fighting;
        [Min(0)] public float clearDelay = 1.5f;
        [Min(.05f)] public float darkenSeconds = .75f, brightenSeconds = 2.5f;
        [Min(1)] public float detectionRadius = 25f;
        public string enemyTag = "Enemy";
        readonly List<GameObject> nearby = new(128);
        MeshRenderer sea;
        MaterialPropertyBlock block;
        static readonly int Storm = Shader.PropertyToID("_Storm");
        float blend, clearAt, nextCheck;
        bool danger;
        public void SetCombat(bool active) { automatic = false; fighting = active; }

        void Awake()
        {
            sea = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            nextCheck = clearAt = 0;
            danger = false;
            blend = -1;
        }
        void OnDisable() { if (sea) sea.enabled = false; }

        bool EnemyNear()
        {
            nearby.Clear();
            GameObject.FindGameObjectsWithTag(enemyTag, nearby);
            var center = transform.position;
            foreach (var enemy in nearby)
                if (enemy && (enemy.transform.position - center).sqrMagnitude <= detectionRadius * detectionRadius)
                    return true;
            return false;
        }

        void LateUpdate()
        {
            bool show = edge && edge.gameObject.activeInHierarchy && edge.enabled;
            if (sea.enabled != show) sea.enabled = show;
            if (!show) { nextCheck = 0; return; }
            float now = Time.time;
            if (!automatic || now >= nextCheck)
            {
                nextCheck = now + .25f;
                danger = automatic ? EnemyNear() : fighting;
                if (danger) clearAt = now + clearDelay;
            }
            float target = danger || now < clearAt ? 1f : 0f;
            float value = blend < 0 ? target : Mathf.MoveTowards(blend, target,
                Time.deltaTime / Mathf.Max(.05f, target > blend ? darkenSeconds : brightenSeconds));
            if (value == blend) return;
            blend = value;
            block.SetFloat(Storm, blend * blend * (3 - 2 * blend));
            sea.SetPropertyBlock(block);
        }
    }
}
