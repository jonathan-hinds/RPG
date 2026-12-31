using RPGClone.Characters;
using RPGClone.Multiplayer;
using RPGClone.Player;
using RPGClone.Services;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPGClone.World
{
    public sealed class MMOGraveyard : MonoBehaviour
    {
        private MMODeathWalk.Site site;
        [SerializeField] private GameObject healer;

        private void Awake()
        {
            // A placed healer is visible for scene authoring. Only a spirit in
            // range can see or interact with it in a running session.
            if (healer) healer.SetActive(false);
        }
        private MMOGraveyardArt art;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Populate;
            SceneManager.sceneLoaded += Populate;
        }

        private static void Populate(Scene scene, LoadSceneMode mode)
        {
            if (!MMORealmConfiguration.UseHighlands || scene.name != MMORealmConfiguration.WorldScene ||
                MMORealmConfiguration.IsServerProcess) return;
            MMOGraveyard oathfire = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out MMOGraveyard yard) &&
                    (yard.transform.position - MMODeathWalk.Oathfire.Center).sqrMagnitude < .01f)
                {
                    oathfire = yard;
                    break;
                }
            if (oathfire)
            {
                oathfire.site = MMODeathWalk.Oathfire;
                if (oathfire.healer)
                    oathfire.healer.GetComponent<MMOSpiritRender>().Configure(true);
                oathfire.enabled = true;
            }
            else Create(MMODeathWalk.Oathfire);
            Create(MMODeathWalk.Redwater);
        }

        // Decorative only. Both movement simulations use the existing walkable terrain.
        public static MMOGraveyard Create(MMODeathWalk.Site site)
        {
            var yard = new GameObject(site.Name + " graveyard").AddComponent<MMOGraveyard>();
            yard.site = site;
            yard.art = MMOGraveyardArt.Load();
            yard.transform.SetPositionAndRotation(site.Center, site.Facing);
            yard.Build();
            return yard;
        }

        private void Place(Mesh mesh, float x, float z, float yaw = 0, float lean = 0, float scale = 1)
        {
            var part = new GameObject(mesh.name);
            part.transform.SetParent(transform, false);
            part.transform.localPosition = new Vector3(x,0,z);
            part.transform.localRotation = Quaternion.Euler(0,yaw,lean);
            part.transform.localScale = Vector3.one * scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = art.stone;
        }

        private void Build()
        {
            for (int i=0; i<4; ++i)
            {
                float step = 2.52f * (i-1.5f);
                Place(art.rail,step,-5.04f);
                Place(art.rail,5.04f,step,-90);
                Place(art.rail,-5.04f,step,90);
                if (i==0 || i==3) Place(art.rail,step,5.04f,180);
            }
            foreach (float side in new[]{-1f,1f})
            {
                Place(art.pillar,side*2.52f,5.04f);
                Place(art.spire,side*3.68f,-3.82f,side*-18,side*3);
                Place(art.arch,side*1.97f,-3.75f,side*-9,side*-5,.84f);
                Place(side<0?art.tablet:art.arch,side*3.4f,-.94f,side*-41,side*8);
                Place(side<0?art.arch:art.tablet,side*3.65f,2.04f,side*-56,side*-10,.92f);
            }
            Place(art.spire,0,-3.97f,0,0,1.49f);
        }

        public GameObject CreateHealer(MMORealmContent content)
        {
            if (healer) return healer;
            healer = Instantiate(Resources.Load<GameObject>("RPGClone/HighlandWalker"), site.Healer, site.Facing, transform);
            healer.name = "Spirit Healer";
            healer.GetComponent<MMOStandardNpcIdentity>().Configure(null, healer.name, site.Name, MMONpcIdentityRole.Friendly, true);
            var model = healer.GetComponent<MMONpcVisualAuthoring>();
            model.Configure(model.AppearanceCatalog, "hair_5", "hair_silver_gray", "face_2",
                content.FindItem("cinderweave_robe")?.EquipmentVisual,
                content.FindItem("cinderweave_handwraps")?.EquipmentVisual,
                content.FindItem("cinderweave_trousers")?.EquipmentVisual,
                content.FindItem("cinderweave_sandals")?.EquipmentVisual);
            healer.transform.localScale = Vector3.one * 1.23f;
            healer.AddComponent<MMOSpiritRender>().Configure(true);
            return healer;
        }

        private void Update()
        {
            bool visible = MMOGameplaySessionService.LocalPlayer.TryGetComponent(out MMOPlayerMotor motor) &&
                motor.Life.phase == MMOLifePhase.Spirit && (motor.transform.position - site.Center).sqrMagnitude < 120*120;
            if (visible && !healer) CreateHealer(MMORealmContent.Current);
            if (healer && healer.activeSelf != visible) healer.SetActive(visible);
            if (visible) healer.transform.position = site.Healer + Vector3.up * (.29f + .065f*Mathf.Sin(Time.time*1.65f));
        }
    }
}
