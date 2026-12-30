using UnityEngine;
using System.Collections.Generic;

// Visual meshes only. RingBoxHit and RingGoalRotator keep using the scene transforms.
[ExecuteAlways]
public sealed class RingPerimeter : MonoBehaviour
{
    public const float OuterRadius = 3.642f;
    public float WallTop => transform.position.y + transform.lossyScale.y * .006f + .304f;
    public float WallBottom => WallTop - .304f - .14f;
    public Transform player, enemy;
    public Material finish;
    readonly List<GameObject> parts = new List<GameObject>();
    readonly List<Vector3> points = new List<Vector3>();
    readonly List<Color> colors = new List<Color>();
    readonly List<int> indices = new List<int>();
    readonly Color steel = new Color(.36f,.42f,.55f);
    readonly Color dark = new Color(.085f,.105f,.19f);
    readonly Color ice = new Color(.43f,.88f,1,.6f);
    Renderer wall;
    MaterialPropertyBlock openings;

    void OnEnable()
    {
        if (!player || !enemy || !finish) return;
        BuildGate(player,new Color(.035f,.7f,1,.6f));
        BuildGate(enemy,new Color(1,.09f,.19f,.6f));
        BuildWall();
        openings = new MaterialPropertyBlock();
        LateUpdate();
    }

    Vector4 Opening(Transform goal)
    {
        var p=goal.position-transform.position;
        var axis=goal.right;
        return new Vector4(p.x,p.z,axis.x,axis.z);
    }

    void LateUpdate()
    {
        if (!wall || !player || !enemy) return;
        wall.transform.position=transform.position+Vector3.up*(transform.lossyScale.y*.006f);
        openings.SetVector("_BlueGate",Opening(player));
        openings.SetVector("_RedGate",Opening(enemy));
        wall.SetPropertyBlock(openings);
    }

    void OnDisable()
    {
        foreach(var go in parts)
        {
            if(!go) continue;
            var mesh=go.GetComponent<MeshFilter>().sharedMesh;
            if(Application.isPlaying) { Destroy(mesh); Destroy(go); }
            else { DestroyImmediate(mesh); DestroyImmediate(go); }
        }
        parts.Clear();
    }

    Renderer Finish(Transform parent,string title)
    {
        var go=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
        go.hideFlags=HideFlags.HideAndDontSave;
        parts.Add(go);
        go.transform.SetParent(parent,false);
        var size=parent.lossyScale;
        go.transform.localScale=new Vector3(1/size.x,1/size.y,1/size.z);
        var mesh=new Mesh {name=title,hideFlags=HideFlags.HideAndDontSave};
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=finish;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        points.Clear();
        colors.Clear();
        indices.Clear();
        return renderer;
    }

    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint)
    {
        int n=points.Count;
        points.Add(a); points.Add(b); points.Add(c); points.Add(d);
        for(int i=0;i<4;i++) colors.Add(tint);
        indices.Add(n); indices.Add(n+1); indices.Add(n+2);
        indices.Add(n); indices.Add(n+2); indices.Add(n+3);
    }

    // Extrude a chamfered panel in the XY plane.
    void Panel(float x,float y,float width,float height,float depth,float bevel,Color face,Color side)
    {
        float w=width/2,h=height/2;
        Vector3 P(int i,float z)
        {
            float dx=(i==0||i==3||i==4||i==7)?w-bevel:w;
            float dy=dx==w?h-bevel:h;
            return new Vector3(x+(i<4?dx:-dx),y+(i<2||i>5?dy:-dy),z);
        }
        for(int i=0;i<8;i++)
        {
            int j=(i+1)%8;
            Quad(P(i,-depth),P(j,-depth),P(j,depth),P(i,depth),side);
        }
        foreach(float z in new[]{-depth,depth})
            for(int i=0;i<3;i++) Quad(P(i,z),P(i+1,z),P(6-i,z),P(7-i,z),face);
    }

    void BuildGate(Transform goal,Color tint)
    {
        var glass=tint; glass.a=.1f;
        var hot=Color.Lerp(tint,Color.white,.63f); hot.a=.6f;
        Panel(0,.055f,1.49f,.44f,.003f,.066f,glass,tint);
        foreach(int sign in new[]{-1,1})
        {
            float y=.055f+sign*.222f;
            Panel(0,y,1.5f,.065f,.105f,.022f,dark,steel);
            Panel(0,y+sign*.035f,1.39f,.009f,.087f,.004f,tint,tint);
            Panel(0,y+sign*.041f,1.35f,.005f,.023f,.002f,hot,hot);
            Panel(0,y,1.45f,.029f,.109f,.01f,tint,tint);
            Panel(0,y,1.41f,.009f,.112f,.003f,hot,hot);
            float x=sign*.758f;
            Panel(x,.045f,.17f,.59f,.141f,.047f,steel,dark);
            Panel(x,.045f,.144f,.55f,.148f,.04f,dark,steel);
            Panel(x,.045f,.086f,.46f,.154f,.031f,steel,dark);
            Panel(x,.045f,.058f,.42f,.157f,.024f,dark,dark);
            foreach(int end in new[]{-1,1})
                Panel(x,.045f+end*.109f,.033f,.151f,.16f,.014f,hot,tint);
            Panel(sign*.68f,.055f,.018f,.45f,.115f,.006f,hot,tint);
        }
        Finish(goal,"Honeycomb goal");
    }

    void Arc(float start,float end,float r,float y,float radius,float height,Color tint)
    {
        Vector3 P(float a,float d,float h) => new Vector3(Mathf.Sin(a)*d,h,Mathf.Cos(a)*d);
        int steps=Mathf.CeilToInt((end-start)*54);
        for(int i=0;i<steps;i++)
        {
            float a=Mathf.Lerp(start,end,(float)i/steps);
            float b=Mathf.Lerp(start,end,(float)(i+1)/steps);
            Quad(P(a,r,y),P(b,r,y),P(b,radius,height),P(a,radius,height),tint);
        }
    }

    void BuildWall()
    {
        const float turn=2*Mathf.PI;
        var lilac=new Color(.62f,.54f,1,.6f);
        Arc(0,turn,3.445f,-.14f,3.445f,.09f,dark);
        Arc(0,turn,3.61f,-.14f,3.61f,.09f,dark);
        Arc(0,turn,3.445f,.09f,3.61f,.09f,steel);
        Arc(0,turn,3.475f,.096f,3.58f,.096f,dark);
        Arc(0,turn,3.52f,.1f,3.52f,.263f,new Color(0,0,0,.3f));
        Arc(0,turn,3.5f,.263f,3.54f,.263f,ice);
        Arc(0,turn,3.47f,.1f,3.49f,.1f,lilac);
        Arc(0,turn,3.54f,.1f,3.56f,.1f,lilac);
        for(int i=0;i<32;i++)
        {
            float a=(i+.5f)*turn/32,b=(i+1.5f)*turn/32;
            foreach(float r in new[]{3.442f,3.613f})
            {
                Arc(a+.006f,b-.006f,r,-.105f,r,.065f,steel);
                float trim=r<3.5f?-.002f:.002f;
                Arc(a+.012f,b-.012f,r+trim,-.083f,r+trim,.041f,dark);
                Arc(a+.052f,b-.052f,r+2*trim,-.028f,r+2*trim,-.011f,ice);
            }
            if(i%2!=0) continue;
            Arc(a-.017f,a+.017f,3.393f,-.11f,3.393f,.22f,dark);
            Arc(a-.017f,a+.017f,3.393f,.22f,3.46f,.302f,steel);
            Arc(a-.017f,a+.017f,3.46f,.302f,3.59f,.302f,dark);
            Arc(a-.017f,a+.017f,3.59f,.302f,OuterRadius,.2f,steel);
            Arc(a-.017f,a+.017f,OuterRadius,.2f,OuterRadius,-.11f,dark);
            Arc(a-.009f,a+.009f,3.47f,.304f,3.58f,.304f,steel);
        }
        wall=Finish(transform,"Ion perimeter");
    }
}
