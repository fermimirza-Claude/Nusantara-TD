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

        public static void Attach(Transform tower, ElementRecipe recipe)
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
            }
            else Sigil(root,recipe.First,.51f);
        }

        static void Sigil(Transform root,TowerElement e,float side)
        {
            Mesh mesh; Vector3 scale, rotation;
            switch(e)
            {
                case TowerElement.Fire: mesh=MeshFactory.Cone(6);scale=new Vector3(.18f,.32f,.18f);rotation=Vector3.zero;break;
                case TowerElement.Water: mesh=MeshFactory.Ico(1);scale=new Vector3(.20f,.28f,.20f);rotation=Vector3.zero;break;
                case TowerElement.Earth: mesh=MeshFactory.Cube();scale=Vector3.one*.20f;rotation=new Vector3(0,45,20);break;
                default: mesh=MeshFactory.Ring2(.64f,16);scale=Vector3.one*.32f;rotation=new Vector3(65,0,0);break;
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
