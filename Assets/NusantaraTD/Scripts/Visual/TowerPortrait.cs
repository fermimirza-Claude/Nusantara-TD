using UnityEngine;

namespace NusantaraTD
{
    /// <summary>Preview satu model menara dengan fusi; kamera terisolasi dan hanya aktif saat terlihat.</summary>
    public class TowerPortrait : MonoBehaviour
    {
        static TowerPortrait inst;
        Camera cam;
        RenderTexture rt;
        Transform stage, model, attackFx;
        Transform attackProjectile, attackRing; float attackTime=-1f; Vector3 attackOrigin; TowerKind previewKind;
        string key;
        int lastUse;
        float yaw;
        public static Texture Get(ElementRecipe recipe, int branch=1,int ornament=-1)
        {
            if(recipe==null) return null;
            if(inst==null)
            {
                var go=new GameObject("TowerPortrait"); Object.DontDestroyOnLoad(go);
                inst=go.AddComponent<TowerPortrait>();
            }
            inst.lastUse=Time.frameCount;
            inst.Show(recipe,branch==2?2:1,ornament<0?Live.EquippedFusionOrnament:ornament);
            return inst.rt;
        }
        public static void PlayAttack()
        {
            if(inst==null || inst.model==null || inst.attackFx==null)return;
            inst.attackTime=0f; inst.attackFx.gameObject.SetActive(true);
        }
        void Show(ElementRecipe recipe,int branch,int ornament)
        {
            if(cam==null)
            {
                stage=new GameObject("PanggungMenara").transform; stage.SetParent(transform,false); stage.position=new Vector3(10,-400,0);
                rt=new RenderTexture(320,320,16,RenderTextureFormat.ARGB32){name="NTD_TowerPortrait",antiAliasing=1};
                var go=new GameObject("KameraMenara"); go.transform.SetParent(transform,false);
                cam=go.AddComponent<Camera>(); cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;
                cam.cullingMask=1<<HeroPortrait.Layer;cam.orthographic=true;cam.nearClipPlane=.1f;cam.farClipPlane=30f;
                cam.targetTexture=rt;cam.allowHDR=false;cam.allowMSAA=false;cam.depth=-9;
            }
            if(!rt.IsCreated())rt.Create(); cam.enabled=true;
            string nextKey=recipe.Id+":"+branch+":"+ornament;
            if(key==nextKey&&model!=null)return;
            key=nextKey; attackTime=-1f;
            if(attackFx!=null){attackFx.gameObject.SetActive(false);Destroy(attackFx.gameObject);attackFx=null;}
            if(model!=null){model.gameObject.SetActive(false);Destroy(model.gameObject);}
            TowerKind kind=TowerKind.Panah;
            foreach(var d in DB.Towers)if(d.Value.id==recipe.TowerId){kind=d.Key;break;}
            // Cabang prototipe A level 5: preview mewakili bentuk dasar fusi, bukan klaim kedua cabang sama.
            model=Models.Tower(kind,5,branch,out _,out _).transform;model.SetParent(stage,false);
            ElementVisual.Attach(model,recipe,ornament);
            SetLayer(model);
            Bounds bounds=new Bounds(stage.position,Vector3.one*.1f);
            foreach(var r in model.GetComponentsInChildren<Renderer>())bounds.Encapsulate(r.bounds);
            var center=bounds.center; float sz=Mathf.Max(bounds.size.y,Mathf.Max(bounds.size.x,bounds.size.z));
            cam.orthographicSize=Mathf.Max(.7f,sz*.71f);cam.transform.position=center+new Vector3(3,2.2f,-4).normalized*7;
            cam.transform.LookAt(center);
            yaw=0;
            previewKind=kind;
            attackFx=new GameObject("IsolatedAttackPreview").transform;
            attackFx.SetParent(stage,false);
            var col=ElementVisual.FusionColor(recipe);
            attackProjectile=Models.P(attackFx,MeshFactory.Ico(0),col,Vector3.zero,Vector3.one*.16f,Vector3.zero,.8f);
            attackRing=Models.P(attackFx,MeshFactory.Ring2(.7f,24),col,Vector3.zero,Vector3.one*.15f,Vector3.zero,.8f);
            attackOrigin=stage.InverseTransformPoint(center)+Vector3.up*.2f;
            SetLayer(attackFx);
            attackFx.gameObject.SetActive(false);
        }
        static void SetLayer(Transform t){t.gameObject.layer=HeroPortrait.Layer;foreach(Transform c in t)SetLayer(c);}
        void Update()
        {
            if(cam==null)return;
            if(Time.frameCount-lastUse>3)
            {
                cam.enabled=false;
                attackTime=-1f;if(attackFx!=null)attackFx.gameObject.SetActive(false);
                if(model!=null&&Time.frameCount-lastUse>300){Destroy(model.gameObject);model=null;key=null;}
                return;
            }
            if(attackTime>=0f&&attackFx!=null)
            {
                attackTime+=Time.unscaledDeltaTime;
                float q=Mathf.Clamp01(attackTime/.85f);
                bool area=previewKind==TowerKind.Gamelan||previewKind==TowerKind.Bambu||previewKind==TowerKind.Pendekar;
                attackProjectile.gameObject.SetActive(!area&&q<.72f);
                attackProjectile.localPosition=attackOrigin+new Vector3(q*.85f,Mathf.Sin(q*Mathf.PI)*.35f,0);
                attackRing.gameObject.SetActive(area||q>=.5f);
                attackRing.localPosition=area?new Vector3(0,.14f,0):attackOrigin+Vector3.right*.65f;
                attackRing.localScale=Vector3.one*Mathf.Lerp(.15f,1.1f,q);
                if(q>=1){attackTime=-1;attackFx.gameObject.SetActive(false);}
            }
            if(model!=null){yaw=(yaw+Time.unscaledDeltaTime*22f)%360f;model.localRotation=Quaternion.Euler(0,yaw,0);}
        }
        void OnDestroy(){if(rt!=null){rt.Release();Destroy(rt);}}
    }
}
