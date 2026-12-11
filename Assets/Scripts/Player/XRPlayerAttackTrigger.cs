using System.Collections.Generic;
using ThroneSiege.AI;
using UnityEngine;

namespace ThroneSiege.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SphereCollider))]
    public sealed class XRPlayerAttackTrigger : MonoBehaviour
    {
        private readonly Dictionary<Collider, CrusaderTankAI> contacts = new Dictionary<Collider, CrusaderTankAI>();
        private SphereCollider trigger;

        private void Awake() => trigger = GetComponent<SphereCollider>();

        private void OnTriggerEnter(Collider other)
        {
            if (!isActiveAndEnabled || other.isTrigger) return;
            if (other.TryGetComponent(out CrusaderTankAI enemy))
                contacts[other] = enemy;
        }

        private void OnTriggerExit(Collider other) => contacts.Remove(other);

        private void OnDisable() => contacts.Clear();

        public bool Contains(CrusaderTankAI enemy)
        {
            if (!isActiveAndEnabled || !trigger.enabled) return false;

            foreach (var contact in contacts)
            {
                Collider other = contact.Key;
                if (contact.Value != enemy || other == null || !other.enabled || !other.gameObject.activeInHierarchy)
                    continue;

                // 텔레포트한 직후에는 물리 엔진의 이탈 알림보다 위치가 먼저 바뀔 수 있다.
                if (Physics.ComputePenetration(trigger, trigger.transform.position, trigger.transform.rotation,
                    other, other.transform.position, other.transform.rotation, out _, out _))
                    return true;
            }
            return false;
        }
    }
}
