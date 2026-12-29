using UnityEngine;
using UnityEngine.UI;

public sealed partial class RingScoreView
{
    RectTransform guide;
    Image confirm;
    bool pressed;
    int openedFrame;
    static readonly Color Amber = new Color(1,.67f,.27f);
    static readonly Color Mint = new Color(.36f,1,.73f);

    public void ShowGuide()
    {
        openedFrame = Time.frameCount;
        hud.gameObject.SetActive(false);
        guide = Box(canvas.transform,"Stage guide",0,0,0,0,new Color(.01f,.015f,.06f,.72f)).rectTransform;
        guide.anchorMax = Vector2.one;
        guide.anchorMin = Vector2.zero;
        var panel = Box(guide,"Briefing",0,0,1090,676,Edge,true).rectTransform;
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one*.5f;
        Box(panel,"Surface",1,1,1088,674,new Color(.028f,.041f,.106f,.99f),true);
        Box(panel,"Stripe",48,39,5,64,Cyan);
        void Line(string value,int x,int y,int width,int size,Color tint)
            => Label(panel,value,x,y,width,size+14,size,tint,TextAnchor.MiddleLeft);
        Line("RING BATTLE     /     STAGE GUIDE",70,30,480,16,Cyan);

        Line("操控藍拍守住藍門，把球打進紅門。先得 5 分獲勝。",514,61,535,21,Color.white);
        Box(panel,"Divider",48,134,994,1,Edge);
        Line("操作方式",48,153,460,24,Cyan);
        void Key(int row,string key,string action)
        {
            int y = 208 + row*48;
            Box(panel,"Key",48,y,154,38,new Color(.09f,.15f,.26f),true);
            Label(panel,key,48,y,154,38,18,Cyan);
            Line(action,218,y+2,338,19,Color.white);
        }
        Key(0,"移動滑鼠","沿圓周移動拍子，碰球自動反彈");
        Key(1,"左鍵","接球時強擊，球凍結時反擊");
        Key(2,"右鍵","接球瞬間精準格擋，化解強擊");
        Key(3,"←   →","切換鍵盤操作，向左或向右移動");
        Key(4,"↑   或   ↓","鍵盤模式下強擊或反擊");
        Key(5,"Esc   /   M","解除游標鎖定  /  返回主選單");
        Key(6,"空白鍵   /   R","跳過進球特寫  /  結算後再玩一局");
        switch (gameObject.scene.path)
        {
            case RingBattleBootstrap.First:
                Line("01   星際競技場",68,56,480,36,Color.white);
                ShowOrbitFields(panel);
                break;
            case RingBattleBootstrap.Second:
                Line("02   第二關",68,56,480,36,Color.white);
                Line("中央柱子",588,153,440,24,Cyan);
                Line("打中柱子會充能，五下充滿後柱子沉入地板。",588,208,454,19,Color.white);
                Line("接著升起三個小板子，打到會稍微加速。",588,248,454,19,Color.white);
                Line("小板子維持 15 秒後收回，柱子再升起。",588,288,454,19,Color.white);
                break;
            case RingBattleBootstrap.Third:
                Line("03   第三關",68,56,480,36,Color.white);
                Line("中央的洞",588,153,440,24,Cyan);
                Line("球打進洞會分成三顆，三顆都能得分。",588,208,454,19,Color.white);
                Line("五秒後只留原本那一顆。場上最多三顆，消失後才能再分裂。",588,248,454,19,Color.white);
                Line("每 22 秒洞會升起旋轉柱，打進側洞會跟著轉，再從一個管口旋出來。",588,288,454,19,Color.white);
                Line("柱子維持 20 秒後變回洞。",588,328,454,19,Color.white);
                break;
            default:
                Line("關卡指南",68,56,480,36,Color.white);
                Line("對戰提示",588,153,440,24,Cyan);
                Line("藍球代表你的球權，紅球代表對手的球權。",588,208,454,19,Color.white);
                break;
        }
        Box(panel,"Divider",48,565,994,1,Edge);
        Line("瞄準技巧",48,590,112,21,Cyan);
        Line("接球時按住攻擊鍵，移動滑鼠或按左右鍵調整旋轉，放開出手。",160,592,571,18,Color.white);
        confirm = Box(panel,"Play",760,585,282,62,Cyan,true);
        Label(panel,"開始對戰     ENTER  ›",760,585,282,62,22,Panel);
    }

    void ShowOrbitFields(RectTransform panel)
    {
        void Line(string value,int x,int y,int width,int size,Color tint)
            => Label(panel,value,x,y,width,size+14,size,tint,TextAnchor.MiddleLeft);
        Line("中央力場",588,153,440,24,Cyan);
        void Field(int y,bool push,string name,string body)
        {
            Color tint = push ? Mint : Amber;
            Box(panel,name,588,y,454,132,new Color(tint.r*.09f+.03f,tint.g*.08f+.045f,tint.b*.07f+.1f),true);
            var icon = RectOf(panel,"Field",606,y+21,90,90);
            void Disc(int radius,Color color)
            {
                var disk = Box(icon,"Orbit",45-radius,45-radius,radius*2,radius*2,color);
                disk.sprite = rounded;
            }
            Disc(41,new Color(tint.r,tint.g,tint.b,.24f));
            Disc(39,Panel);
            if (push)
            {
                for(int i=0;i<3;i++)
                {
                    var edge = Box(icon,"Edge",45,45,35,4,tint).rectTransform;
                    edge.pivot = Vector2.one*.5f;
                    edge.localRotation = Quaternion.Euler(0,0,i*120);
                    edge.anchoredPosition += (Vector2)(edge.localRotation * Vector3.down)*10;
                }
            }
            else
            {
                Disc(22,Amber);
                Disc(18,Color.black);
            }
            for(int i=0;i<4;i++)
            {
                var arrow = Label(icon,"›",45,45,22,34,26,tint).rectTransform;
                arrow.pivot = Vector2.one*.5f;
                arrow.localRotation = Quaternion.Euler(0,0,i*90);
                arrow.anchoredPosition += (Vector2)(arrow.localRotation * Vector3.right)*(push?32:-32);
            }
            Line(name,716,y+11,315,22,tint);
            Label(panel,body,716,y+48,310,70,19,Color.white,TextAnchor.MiddleLeft);
        }
        Field(208,false,"黑洞   /   吸引","越靠近中心，吸力越強。\n球進入核心會繞一圈，沿原方向飛出。");
        Field(354,true,"三角行星   /   排斥","力場會把球向外推。\n從側面切入，讓球轉彎繞過對手。");
        Line("開場 10 秒後切換，之後每 20 秒輪替。",588,499,454,18,Muted);
    }

    public bool ConfirmGuide()
    {
        if (Time.frameCount == openedFrame) return false;
        bool over = RectTransformUtility.RectangleContainsScreenPoint(confirm.rectTransform,Input.mousePosition);
        if (Input.GetMouseButtonDown(0)) pressed = over;
        confirm.color = over ? Color.white : Cyan;
        return (pressed && over && Input.GetMouseButtonUp(0)) ||
            Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
            Input.GetKeyDown(KeyCode.Space);
    }

    public void HideGuide()
    {
        Destroy(guide.gameObject);
        hud.gameObject.SetActive(true);
    }
}
