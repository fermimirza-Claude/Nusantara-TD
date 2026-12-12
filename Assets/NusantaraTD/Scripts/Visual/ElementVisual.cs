using UnityEngine;
using UnityEngine.Rendering;

namespace NusantaraTD
{
    /// <summary>Identitas modular: dua simbol elemen + cincin fusi, mesh/material shared.
    /// Tidak ada Update atau emitter permanen per menara.</summary>
    public static class ElementVisual
    {
        public const string RootName = "PusakaElemen";
        public static Color FusionColor(ElementRecipe r) => r.IsFusion ? Color.Lerp(Tower.ElementColor(r.First), Tower.ElementColor(r.Second), .5f) : Tower.ElementColor(r.First);

        public static void Attach(Transform tower, ElementRecipe recipe,int ornament=-1)
        {
            if (tower == null || recipe == null) return;
            var old=tower.Find(RootName);
            if(old!=null){old.name=RootName+"_Retired";old.gameObject.SetActive(false); Object.Destroy(old.gameObject);}
            var root=new GameObject(RootName).transform;
            root.SetParent(tower,false);
            var color=FusionColor(recipe);
            Add(root,MeshFactory.Ring(.86f,24),color,new Vector3(0,.075f,0),new Vector3(1.27f,1,1.27f),Vector3.zero);
            if(recipe.IsFusion)
            {
                Add(root,MeshFactory.Ring(.91f,24),Tower.ElementColor(recipe.Second),new Vector3(0,.081f,0),new Vector3(1.14f,1,1.14f),Vector3.zero);
                Sigil(root,recipe.First,-.51f);
                Sigil(root,recipe.Second,.51f);
                AddOrnament(root,ornament<0?Live.EquippedFusionOrnament:ornament);
            }
            else Sigil(root,recipe.First,.51f);
        }


        public static void AttachLegendary(Transform tower,TowerElement e)
        {
            if(tower==null||e==TowerElement.None)return;
            var root=tower.Find(RootName);if(root==null)return;
            Add(root,MeshFactory.Ring(.91f,24),Tower.ElementColor(e),new Vector3(0,.10f,0),new Vector3(1.47f,1,1.47f),Vector3.zero);
            Sigil(root,e,0f);
            Add(root,MeshFactory.Ico(0),Tower.ElementColor(e),new Vector3(0,.70f,.42f),new Vector3(.16f,.30f,.16f),new Vector3(0,45,0));
        }
        static void AddOrnament(Transform root,int ornament)
        {
            if(ornament==1)
                Add(root,MeshFactory.Ring2(.78f,24),new Color(.99f,.52f,.23f),new Vector3(0,.12f,0),new Vector3(1.48f,1f,1.48f),Vector3.zero);
            else if(ornament==2)
                for(int i=0;i<3;i++)
                {
                    float angle=i*Mathf.PI*2f/3f;
                    var point=new Vector3(Mathf.Cos(angle)*.62f,.21f,Mathf.Sin(angle)*.62f);
                    Add(root,MeshFactory.Ico(0),new Color(.28f,1f,.68f),point,new Vector3(.14f,.28f,.14f),new Vector3(0,45,12));
                }
        }

        static void Sigil(Transform root,TowerElement e,float side)
        {
            Mesh mesh; Vector3 scale, rotation;
            switch(e)
            {
                case TowerElement.Fire: mesh=MeshFactory.Cone(6);scale=new Vector3(.18f,.32f,.18f);rotation=Vector3.zero;break;
                case TowerElement.Water: mesh=MeshFactory.Ico(1);scale=new Vector3(.20f,.28f,.20f);rotation=Vector3.zero;break;
                case TowerElement.Earth: mesh=MeshFactory.Cube();scale=Vector3.one*.20f;rotation=new Vector3(0,45,20);break;
                case TowerElement.Wind: mesh=MeshFactory.Ring2(.64f,16);scale=Vector3.one*.32f;rotation=new Vector3(65,0,0);break;
                case TowerElement.Thunder: mesh=MeshFactory.Cube();scale=new Vector3(.11f,.36f,.11f);rotation=new Vector3(0,0,29);break;
                case TowerElement.Ice: mesh=MeshFactory.Ico(0);scale=new Vector3(.17f,.38f,.17f);rotation=new Vector3(0,45,0);break;
                case TowerElement.Light: mesh=MeshFactory.Ring2(.42f,12);scale=Vector3.one*.32f;rotation=new Vector3(90,0,0);break;
                default: mesh=MeshFactory.Cone(4);scale=new Vector3(.27f,.28f,.27f);rotation=new Vector3(180,0,0);break;
            }
            Add(root,mesh,Tower.ElementColor(e),new Vector3(side,.27f,.27f),scale,rotation);
        }

        static void Add(Transform root,Mesh mesh,Color color,Vector3 position,Vector3 scale,Vector3 rotation)
        {
            var t=Models.P(root,mesh,color,position,scale,rotation,.65f);
            var rend=t.GetComponent<MeshRenderer>();rend.shadowCastingMode=ShadowCastingMode.Off;rend.receiveShadows=false;
        }
    }
}


