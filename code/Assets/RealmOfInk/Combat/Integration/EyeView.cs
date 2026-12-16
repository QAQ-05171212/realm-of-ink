using UnityEngine;

namespace RealmOfInk.Combat.Integration
{
    // Called after OrbitCamera places the eye at the player anchor.
    sealed class EyeView
    {
        readonly Studio art;
        Transform root,left,right,seal;
        Camera lens;
        Vector3 last;
        float step,weight,near,fov,lean,nod;
        bool free,ownsLock;
        public bool Bob { get; private set; }=true;
        public EyeView(Studio studio) { art=studio; }

        public void Release()
        {
            if(!ownsLock) return;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            ownsLock=false;
        }

        public void Hide()
        {
            Release();
            if(root && root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(false);
                lens.nearClipPlane=near;
                lens.fieldOfView=fov;
            }
        }

        public void Draw(Camera view, Vector3 anchor, float flash, Encounter fight, bool manual)
        {
            if(!root || view!=lens)
            {
                Hide();
                if(root) Object.Destroy(root.gameObject);
                lens=view;
                root=Studio.Joint(view.transform,"First person");
                left=art.Model(root,"Seal hand",31,Vector3.zero);
                right=art.Model(root,"Brush hand",32,Vector3.zero);
                seal=art.Model(root,"Solar seal",33,Vector3.zero);
                root.gameObject.SetActive(false);
            }
            if(!root.gameObject.activeSelf)
            {
                root.gameObject.SetActive(true);
                near=view.nearClipPlane;
                fov=view.fieldOfView;
                view.nearClipPlane=.05f;
                view.fieldOfView=75;
                last=anchor;
                weight=step=lean=nod=0;
                free=false;
            }
            if(Input.GetKeyDown(KeyCode.N)) Bob=!Bob;
            if(Input.GetKeyDown(KeyCode.LeftAlt)||Input.GetKeyDown(KeyCode.RightAlt)) free=!free;
            if(Input.GetKeyDown(KeyCode.Escape)) free=true;
            if(Input.GetMouseButtonDown(1)) free=false;
            if(!manual || free || !Application.isFocused || Application.isBatchMode) Release();
            else if(!ownsLock || Cursor.lockState!=CursorLockMode.Locked)
            {
                Cursor.lockState=CursorLockMode.Locked;
                Cursor.visible=false;
                ownsLock=true;
            }
            Vector3 delta=anchor-last;
            last=anchor;
            delta.y=0;
            float dt=Time.deltaTime,dist=delta.magnitude,response=1-Mathf.Exp(-13*dt);
            if(dist>1) dist=0;
            step+=dist*2.36f;
            weight=Mathf.Lerp(weight,Mathf.Min(1.3f,dist/Mathf.Max(.01f,dt)/4),response);
            lean=Mathf.Lerp(lean,ownsLock?Mathf.Clamp(Input.GetAxisRaw("Mouse X")*.3f,-1,1):0,response);
            nod=Mathf.Lerp(nod,ownsLock?Mathf.Clamp(-Input.GetAxisRaw("Mouse Y")*.3f,-1,1):0,response);
            float sway=Mathf.Sin(step)*weight,bounce=Mathf.Sin(step*2)*weight;
            if(Bob) view.transform.position+=Vector3.up*(.036f*bounce);
            float cast=Mathf.Clamp01(flash*4+(fight==null?0:(fight.Descent+fight.Ascent)*3));
            float swing=fight!=null && fight.Swing?Mathf.Sin(Mathf.PI*fight.Motion/fight.Duration):0;
            float charge=fight?.Action==Move.Charge?Mathf.Min(1,fight.Motion*2):0;
            float magic=Mathf.Max(cast,Mathf.Max(charge,fight?.Ward>0 ? .45f : 0));
            float h=.004f*Mathf.Sin(Time.time*2.35f)-.009f*bounce+.022f*nod;
            root.localScale=new Vector3(Mathf.Min(1,view.aspect/.98f),1,1);
            left.localPosition=new Vector3(-.267f+.014f*sway+.054f*magic-.03f*lean,-.217f+h+.018f*sway+.103f*magic,.475f-.026f*sway+.066f*magic);
            left.localRotation=Quaternion.Euler(-16-magic*34,30+lean*7,-14+6*sway);
            right.localPosition=new Vector3(.314f+.013f*sway-.19f*swing-.04f*cast-.03f*lean,-.208f+h-.019f*sway+.052f*cast+.086f*swing+.04f*charge,.487f+.028f*sway+.13f*swing-.046f*charge);
            right.localRotation=Quaternion.Euler(13+26*swing+10*cast,1,12+3*sway+48*swing-17*charge-9*lean);
            seal.gameObject.SetActive(magic>.01f || swing>.01f);
            seal.localPosition=left.localPosition+new Vector3(.041f,.148f,.13f);
            seal.localRotation=Quaternion.Euler(0,0,Time.time*149);
            seal.localScale=Vector3.one*(.55f+.45f*Mathf.Max(magic,swing));
        }
    }
}
