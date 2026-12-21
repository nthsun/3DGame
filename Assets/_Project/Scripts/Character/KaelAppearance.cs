using UnityEngine;

namespace ShadowArena.Character
{
    [DisallowMultipleComponent]
    public sealed class KaelAppearance : MonoBehaviour
    {
        [SerializeField] private Transform rightWeaponSocket;
        [SerializeField] private Transform leftWeaponSocket;
        [SerializeField] private GameObject defaultWeapon;
        [SerializeField] private GameObject helmet;
        [SerializeField] private GameObject cape;
        [SerializeField] private SkinnedMeshRenderer armor;

        private GameObject equippedWeapon;
        private GameObject previewWeapon;
        private GameObject frostfireWeapon;
        private GameObject shardpiercerWeapon;
        private GameObject emeraldWeapon;
        private Renderer[] emeraldRenderers;
        private Renderer[] badgeRenderers;
        private bool[] badgeVisibility;
        internal Transform GuardianCore { get; private set; }
        internal Transform ShardpiercerTip { get; private set; }
        internal bool ShardpiercerVisible => shardpiercerWeapon != null && shardpiercerWeapon.activeInHierarchy;
        internal Transform FrostfireBladeBase { get; private set; }
        internal Transform FrostfireBladeTip { get; private set; }
        internal bool FrostfireVisible => frostfireWeapon != null && frostfireWeapon.activeInHierarchy;
        private bool restoreDefaultWeapon;
        private bool restoreEquippedWeapon;

        internal bool IsWeaponPreviewing => previewWeapon != null;

        public Transform RightWeaponSocket => rightWeaponSocket;
        public Transform LeftWeaponSocket => leftWeaponSocket;
        internal GameObject DefaultWeapon => defaultWeapon;

        internal bool TryShowWeaponPreview(GameObject visualPrefab)
        {
            if (!isActiveAndEnabled || visualPrefab == null || rightWeaponSocket == null || IsWeaponPreviewing)
                return false;

            restoreDefaultWeapon = defaultWeapon != null && defaultWeapon.activeSelf;
            restoreEquippedWeapon = equippedWeapon != null && equippedWeapon.activeSelf;
            if (restoreDefaultWeapon) defaultWeapon.SetActive(false);
            if (restoreEquippedWeapon) equippedWeapon.SetActive(false);
            previewWeapon = Instantiate(visualPrefab, rightWeaponSocket, false);
            return true;
        }

        internal void ClearWeaponPreview()
        {
            if (previewWeapon != null)
            {
                previewWeapon.SetActive(false);
                Destroy(previewWeapon);
            }
            previewWeapon = null;

            if (restoreDefaultWeapon && defaultWeapon != null) defaultWeapon.SetActive(true);
            if (restoreEquippedWeapon && equippedWeapon != null) equippedWeapon.SetActive(true);
            restoreDefaultWeapon = restoreEquippedWeapon = false;
        }

        internal static bool ReadFrostfireMarkers(GameObject model, out Transform bladeStart, out Transform bladeEnd)
        {
            var grip = model != null ? model.transform.Find("Grip") : null;
            bladeStart = grip != null ? grip.Find("Blade Base") : null;
            bladeEnd = grip != null ? grip.Find("Blade Tip") : null;
            return bladeStart != null && bladeEnd != null &&
                (bladeStart.localPosition - bladeEnd.localPosition).sqrMagnitude > .001f;
        }

        internal bool ShowFrostfire(GameObject visualPrefab)
        {
            if (!isActiveAndEnabled || rightWeaponSocket == null || IsWeaponPreviewing ||
                !ReadFrostfireMarkers(visualPrefab, out _, out _)) return false;
            if (frostfireWeapon == null)
            {
                frostfireWeapon = Instantiate(visualPrefab, rightWeaponSocket, false);
                ReadFrostfireMarkers(frostfireWeapon, out var bladeStart, out var bladeEnd);
                FrostfireBladeBase = bladeStart;
                FrostfireBladeTip = bladeEnd;
            }

            defaultWeapon.SetActive(false);
            frostfireWeapon.SetActive(true);
            return true;
        }

        internal void HideFrostfire()
        {
            if (frostfireWeapon == null || !frostfireWeapon.activeSelf) return;
            frostfireWeapon.SetActive(false);
            if (defaultWeapon != null) defaultWeapon.SetActive(true);
        }

        internal bool ShowShardpiercer(GameObject prefab)
        {
            if (!isActiveAndEnabled || rightWeaponSocket == null || IsWeaponPreviewing || FrostfireVisible ||
                prefab == null || prefab.transform.Find("SpearTip") == null) return false;
            if (shardpiercerWeapon == null)
            {
                shardpiercerWeapon = Instantiate(prefab, rightWeaponSocket, false);
                ShardpiercerTip = shardpiercerWeapon.transform.Find("SpearTip");
            }
            defaultWeapon.SetActive(false);
            shardpiercerWeapon.SetActive(true);
            return true;
        }

        internal void HideShardpiercer()
        {
            if (shardpiercerWeapon == null || !shardpiercerWeapon.activeSelf) return;
            shardpiercerWeapon.SetActive(false);
            if (defaultWeapon != null) defaultWeapon.SetActive(true);
        }

        private Transform FindBadgeShield() => leftWeaponSocket != null && leftWeaponSocket.parent != null
            ? leftWeaponSocket.parent.Find("Badge_Shield") : null;

        internal bool CanShowEmerald(GameObject prefab) => isActiveAndEnabled &&
            FindBadgeShield() != null && defaultWeapon != null && prefab != null &&
            prefab.transform.Find("GuardianCore") != null;

        internal bool ShowEmerald(GameObject prefab)
        {
            if (!CanShowEmerald(prefab) || IsWeaponPreviewing) return false;
            if (emeraldWeapon == null)
            {
                emeraldWeapon = Instantiate(prefab, leftWeaponSocket, false);
                GuardianCore = emeraldWeapon.transform.Find("GuardianCore");
                emeraldRenderers = emeraldWeapon.GetComponentsInChildren<Renderer>(true);
                badgeRenderers = FindBadgeShield().GetComponentsInChildren<Renderer>(true);
                badgeVisibility = new bool[badgeRenderers.Length];
            }
            for (int i = 0; i < badgeRenderers.Length; i++)
            {
                badgeVisibility[i] = badgeRenderers[i].enabled;
                badgeRenderers[i].enabled = false;
            }
            emeraldWeapon.SetActive(true);
            PresentEmeraldHeavy(false);
            return true;
        }

        internal void PresentEmeraldHeavy(bool heavy)
        {
            if (emeraldWeapon == null || !emeraldWeapon.activeSelf) return;
            defaultWeapon.SetActive(heavy);
            // The stock two-handed Heavy passes through the left shield's footprint.
            foreach (var renderer in emeraldRenderers) renderer.enabled = !heavy;
        }

        internal void HideEmerald()
        {
            if (emeraldWeapon == null || !emeraldWeapon.activeSelf) return;
            emeraldWeapon.SetActive(false);
            for (int i = 0; i < badgeRenderers.Length; i++)
                if (badgeRenderers[i] != null) badgeRenderers[i].enabled = badgeVisibility[i];
            if (defaultWeapon != null) defaultWeapon.SetActive(true);
        }

        private void OnDisable()
        {
            ClearWeaponPreview();
            HideFrostfire();
            HideShardpiercer();
            HideEmerald();
        }

        public void SetWeapon(GameObject weaponPrefab)
        {
            ClearWeaponPreview();
            HideFrostfire();
            HideShardpiercer();
            HideEmerald();
            if (equippedWeapon != null)
            {
                equippedWeapon.SetActive(false);
                Destroy(equippedWeapon);
            }

            defaultWeapon.SetActive(weaponPrefab == null);
            equippedWeapon = weaponPrefab != null ? Instantiate(weaponPrefab, rightWeaponSocket, false) : null;
        }

        public void SetHelmetVisible(bool visible) => helmet.SetActive(visible);

        public void SetCapeVisible(bool visible) => cape.SetActive(visible);

        public void SetArmorMaterial(Material material)
        {
            if (material != null)
            {
                armor.sharedMaterial = material;
            }
        }
    }
}
