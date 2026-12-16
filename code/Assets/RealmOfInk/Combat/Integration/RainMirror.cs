using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    // Reflect the view through a horizontal plane. The virtual camera is never
    // part of the normal render loop, and the pool cannot sample itself.
    sealed class RainMirror
    {
        readonly MeshRenderer pavement;
        readonly MaterialPropertyBlock block=new();
        readonly Camera camera;
        RenderTexture target;
        public bool Enabled { get; set; }=true;
        public int Width=>target?target.width:0;
        public int Height=>target?target.height:0;

        public RainMirror(Transform floor)
        {
            pavement=floor.GetComponent<MeshRenderer>();
            pavement.GetPropertyBlock(block);
            camera=Studio.Joint(floor.parent,"Rain reflection").gameObject.AddComponent<Camera>();
            camera.enabled=false;
        }

        public void Draw(Camera view, Vector4 impact)
        {
            block.SetVector("_Impact",impact);
            bool render=Enabled && SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null;
            block.SetFloat("_Reflect",render?1:0);
            if(render)
            {
                int width=Mathf.Clamp(view.pixelWidth/2,320,960);
                int height=Mathf.Clamp(Mathf.RoundToInt(width/view.aspect),160,960);
                if(!target || target.width!=width || target.height!=height)
                {
                    Dispose();
                    target=new RenderTexture(width,height,24){name="Rain courtyard",wrapMode=TextureWrapMode.Clamp};
                    block.SetTexture("_RainImage",target);
                }
                float y=pavement.bounds.max.y;
                var mirror=Matrix4x4.TRS(Vector3.up*(2*y),Quaternion.identity,new Vector3(1,-1,1));
                camera.CopyFrom(view);
                camera.enabled=false;
                camera.targetTexture=target;
                camera.useOcclusionCulling=false;
                camera.transform.position=mirror.MultiplyPoint3x4(view.transform.position);
                camera.worldToCameraMatrix=view.worldToCameraMatrix*mirror;
                camera.projectionMatrix=view.projectionMatrix;
                // Clip anything below the paving, including the lower courtyard.
                Vector4 plane=camera.worldToCameraMatrix.inverse.transpose*new Vector4(0,1,0,-y-.005f);
                camera.projectionMatrix=camera.CalculateObliqueMatrix(plane);
                var hands=view.transform.Find("First person");
                bool shown=hands && hands.gameObject.activeSelf;
                bool winding=GL.invertCulling;
                try
                {
                    pavement.enabled=false;
                    if(shown) hands.gameObject.SetActive(false);
                    GL.invertCulling=!winding;
                    camera.Render();
                }
                finally
                {
                    GL.invertCulling=winding;
                    pavement.enabled=true;
                    if(shown) hands.gameObject.SetActive(true);
                }
            }
            pavement.SetPropertyBlock(block);
        }

        public void Dispose()
        {
            if(!target) return;
            if(camera) camera.targetTexture=null;
            target.Release();
            Object.Destroy(target);
            target=null;
        }
    }
}
