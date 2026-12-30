using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class ZoneZeroGame : MonoBehaviour
{
    public int botCount = 6;
    public float playerHealth = 100;
    public int ammo = 30, reserveAmmo = 120, kills = 0;
    CharacterController controller;
    Camera cam;
    float speed = 5f, gravity = -20f, verticalVelocity, fireCooldown, reloadTimer;
    int magSize = 30;
    Text hud;
    GameObject gun;
    readonly List<BotAI> bots = new List<BotAI>();
    bool gameStarted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        if (FindObjectOfType<ZoneZeroGame>() == null) new GameObject("ZONE ZERO Runtime").AddComponent<ZoneZeroGame>();
    }

    void Start() {
        Application.targetFrameRate = 60;
        BuildWorld();
        BuildPlayer();
        BuildUI();
        SpawnBots(botCount);
        gameStarted = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    Material Mat(Color c, float metallic=0f) {
        var m = new Material(Shader.Find("Standard")); m.color=c; m.SetFloat("_Metallic",metallic); m.SetFloat("_Glossiness",0.25f); return m;
    }
    GameObject Cube(string n, Vector3 p, Vector3 s, Material m) {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube); o.name=n; o.transform.position=p; o.transform.localScale=s; o.GetComponent<Renderer>().material=m; return o;
    }
    void BuildWorld() {
        var floor=Mat(new Color(.19f,.22f,.22f)); var concrete=Mat(new Color(.32f,.34f,.33f)); var dark=Mat(new Color(.10f,.12f,.13f)); var hazard=Mat(new Color(.75f,.28f,.06f));
        Cube("Ground",new Vector3(0,-.5f,0),new Vector3(44,1,44),floor);
        Cube("North wall",new Vector3(0,2,22),new Vector3(44,4,1),concrete);
        Cube("South wall",new Vector3(0,2,-22),new Vector3(44,4,1),concrete);
        Cube("East wall",new Vector3(22,2,0),new Vector3(1,4,44),concrete);
        Cube("West wall",new Vector3(-22,2,0),new Vector3(1,4,44),concrete);
        for(int i=0;i<12;i++){
            float x=-16+(i%4)*10, z=-13+(i/4)*13;
            Cube("Concrete cover",new Vector3(x,0.8f,z),new Vector3(3.2f,1.6f,2.1f),i%3==0?hazard:dark);
            if(i%2==0) Cube("Crate",new Vector3(x+2.7f,.7f,z+1.5f),new Vector3(1.4f,1.4f,1.4f),concrete);
        }
        for(int i=0;i<5;i++) Cube("Factory column",new Vector3(-18+i*9,3,18),new Vector3(.8f,6,.8f),dark);
        RenderSettings.ambientLight=new Color(.48f,.49f,.5f);
        var light=new GameObject("Moon light").AddComponent<Light>(); light.type=LightType.Directional; light.intensity=1.1f; light.transform.rotation=Quaternion.Euler(45,-35,0);
    }
    void BuildPlayer() {
        var p=new GameObject("Player"); p.transform.position=new Vector3(0,0,-16);
        controller=p.AddComponent<CharacterController>(); controller.height=1.8f; controller.radius=.35f; controller.center=new Vector3(0,.9f,0);
        var co=p.AddComponent<PlayerMarker>();
        var c=new GameObject("FPS Camera"); c.transform.SetParent(p.transform); c.transform.localPosition=new Vector3(0,1.58f,0); cam=c.AddComponent<Camera>(); cam.fieldOfView=78;
        var gunmat=Mat(new Color(.08f,.09f,.09f),.65f);
        gun=GameObject.CreatePrimitive(PrimitiveType.Cube); gun.name="View weapon"; gun.transform.SetParent(cam.transform); gun.transform.localPosition=new Vector3(.28f,-.23f,.55f); gun.transform.localRotation=Quaternion.Euler(0,-4,0); gun.transform.localScale=new Vector3(.16f,.16f,.65f); gun.GetComponent<Renderer>().material=gunmat; Destroy(gun.GetComponent<Collider>());
        var barrel=GameObject.CreatePrimitive(PrimitiveType.Cylinder); barrel.transform.SetParent(cam.transform); barrel.transform.localPosition=new Vector3(.28f,-.19f,.9f); barrel.transform.localRotation=Quaternion.Euler(90,0,0); barrel.transform.localScale=new Vector3(.045f,.22f,.045f); barrel.GetComponent<Renderer>().material=gunmat; Destroy(barrel.GetComponent<Collider>());
    }
    void BuildUI() {
        var canvasObj=new GameObject("HUD Canvas"); var canvas=canvasObj.AddComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvasObj.AddComponent<CanvasScaler>().uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; canvasObj.AddComponent<GraphicRaycaster>();
        var root=canvasObj.transform;
        hud=MakeText(root,"HUD",new Vector2(18,-18),new Vector2(0,1),22,Color.white);
        MakeText(root,"Crosshair",Vector2.zero,new Vector2(.5f,.5f),30,new Color(1,.75f,.3f)).text="+";
        var hint=MakeText(root,"Hint",new Vector2(0,20),new Vector2(.5f,0),15,Color.white); hint.text="WASD — движение  |  мышь — обзор  |  ЛКМ — огонь  |  R — перезарядка";
    }
    Text MakeText(Transform parent,string n,Vector2 pos,Vector2 anchor,int size,Color color) {
        var go=new GameObject(n); go.transform.SetParent(parent,false); var t=go.AddComponent<Text>(); t.font=Resources.GetBuiltinResource<Font>("Arial.ttf"); t.fontSize=size; t.color=color; t.alignment=TextAnchor.UpperLeft; var r=t.rectTransform; r.anchorMin=r.anchorMax=anchor; r.anchoredPosition=pos; r.sizeDelta=new Vector2(800,100); return t;
    }
    void SpawnBots(int count) {
        var body=Mat(new Color(.20f,.27f,.24f)); var helmet=Mat(new Color(.08f,.12f,.1f));
        for(int i=0;i<count;i++){
            var b=new GameObject("Enemy Bot"); b.transform.position=new Vector3(Random.Range(-17,17),0,Random.Range(-7,15));
            var bodyObj=GameObject.CreatePrimitive(PrimitiveType.Capsule); bodyObj.transform.SetParent(b.transform); bodyObj.transform.localPosition=new Vector3(0,.9f,0); bodyObj.transform.localScale=new Vector3(.75f,.9f,.75f); bodyObj.GetComponent<Renderer>().material=body;
            var head=GameObject.CreatePrimitive(PrimitiveType.Sphere); head.transform.SetParent(b.transform); head.transform.localPosition=new Vector3(0,1.8f,0); head.transform.localScale=Vector3.one*.5f; head.GetComponent<Renderer>().material=helmet;
            foreach(var col in b.GetComponentsInChildren<Collider>()) col.isTrigger=true;
            var ai=b.AddComponent<BotAI>(); ai.game=this; bots.Add(ai);
        }
    }
    void Update() {
        if(!gameStarted)return;
        if(reloadTimer>0){reloadTimer-=Time.deltaTime;if(reloadTimer<=0){int n=Mathf.Min(magSize-ammo,reserveAmmo);ammo+=n;reserveAmmo-=n;}}
        if(controller!=null) {
            float mx=Input.GetAxis("Mouse X")*2.2f, my=Input.GetAxis("Mouse Y")*2.0f;
            transformPlayerYaw(mx,my);
            Vector3 move=(transform.forward*Input.GetAxisRaw("Vertical")+transform.right*Input.GetAxisRaw("Horizontal")).normalized*speed;
            if(controller.isGrounded)verticalVelocity=-1f; else verticalVelocity+=gravity*Time.deltaTime;
            move.y=verticalVelocity; controller.Move(move*Time.deltaTime);
        }
        if(Input.GetMouseButton(0)) Shoot();
        if(Input.GetKeyDown(KeyCode.R)) Reload();
        if(Input.GetKeyDown(KeyCode.G)) {
            var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name="Grenade";g.transform.position=cam.transform.position+cam.transform.forward*.8f;g.transform.localScale=Vector3.one*.18f;
            var rb=g.AddComponent<Rigidbody>();rb.AddForce(cam.transform.forward*9+Vector3.up*3,ForceMode.VelocityChange);Destroy(g,2.2f);
        }
        if(hud)hud.text=$"ZONE ZERO  //  TACTICAL\nHP: {Mathf.CeilToInt(playerHealth)}   AMMO: {ammo}/{reserveAmmo}\nKILLS: {kills}   ENEMIES: {bots.Count}";
        if(playerHealth<=0){gameStarted=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;hud.text+="\n\nYOU ARE DOWN — перезапусти сцену";}
    }
    float pitch;
    void transformPlayerYaw(float mx,float my) {
        if(controller != null) controller.transform.Rotate(0,mx,0);
        pitch=Mathf.Clamp(pitch-my,-80,80); cam.transform.localRotation=Quaternion.Euler(pitch,0,0);
    }
    void Shoot() {
        if(fireCooldown>0||reloadTimer>0)return; fireCooldown=.12f;
        if(ammo<=0){Reload();return;} ammo--;
        if(Physics.Raycast(cam.transform.position,cam.transform.forward,out RaycastHit hit,90f)) {
            var bot=hit.collider.GetComponentInParent<BotAI>(); if(bot!=null)bot.TakeDamage(40);
            var impact=GameObject.CreatePrimitive(PrimitiveType.Sphere);impact.transform.position=hit.point;impact.transform.localScale=Vector3.one*.07f;Destroy(impact.GetComponent<Collider>());Destroy(impact,.3f);
        }
    }
    void LateUpdate(){if(fireCooldown>0)fireCooldown-=Time.deltaTime;}
    public void BotKilled(BotAI b){bots.Remove(b);kills++;Destroy(b.gameObject,0.05f);Invoke(nameof(RespawnBot),2f);}
    void RespawnBot(){if(gameStarted)SpawnBots(1);}
    public void Hurt(float damage){playerHealth-=damage;}
    void Reload(){if(reloadTimer<=0&&ammo<magSize&&reserveAmmo>0)reloadTimer=1.35f;}
}
public class PlayerMarker:MonoBehaviour{}
public class BotAI:MonoBehaviour {
    public ZoneZeroGame game; float hp=100, attackTimer=0;
    void Update(){
        if(game==null)return;
        var player=FindObjectOfType<ZoneZeroGame>(); if(player==null)return;
        var p=GameObject.Find("Player");if(p==null)return;
        Vector3 delta=p.transform.position-transform.position;delta.y=0;float d=delta.magnitude;
        if(d>2.6f){transform.position+=delta.normalized*1.6f*Time.deltaTime;transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(delta),5*Time.deltaTime);}
        attackTimer-=Time.deltaTime;if(d<12&&attackTimer<=0){attackTimer=1.2f;game.Hurt(Random.Range(3f,8f));}
    }
    public void TakeDamage(float amount){hp-=amount;if(hp<=0&&game!=null)game.BotKilled(this);}
}
