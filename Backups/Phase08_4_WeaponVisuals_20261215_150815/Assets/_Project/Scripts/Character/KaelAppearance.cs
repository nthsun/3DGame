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

        public Transform RightWeaponSocket => rightWeaponSocket;
        public Transform LeftWeaponSocket => leftWeaponSocket;

        public void SetWeapon(GameObject weaponPrefab)
        {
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
