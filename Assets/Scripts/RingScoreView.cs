using UnityEngine;
using UnityEngine.UI;

// Non-interactive overlay. The ball and goal stay visible above the result card.
public sealed class RingScoreView : MonoBehaviour
{
    static readonly Color Cyan = new Color(.21f,.94f,1);
    static readonly Color Pink = new Color(1,.29f,.52f);
    static readonly Color Muted = new Color(.72f,.77f,.9f);
    static readonly Color Panel = new Color(.027f,.038f,.105f,.95f);
    static readonly Color Edge = new Color(.57f,.74f,1,.32f);
    Font font;
    Canvas canvas;
    RectTransform hud, card, progress;
    CanvasGroup result;
    Text livePlayer, liveEnemy, player, enemy, title, subtitle, hint;
    Image accent, fill;
    Sprite rounded;
    Texture2D texture;

    void Awake()
    {
        font = Font.CreateDynamicFontFromOSFont(new[]{"Microsoft JhengHei","PingFang TC","Noto Sans CJK TC","Arial"}, 36);
        texture = new Texture2D(48,48,TextureFormat.RGBA32,false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y=0; y<48; y++)
        for (int x=0; x<48; x++)
        {
            float d = Vector2.Distance(new Vector2(x,y),new Vector2(23.5f,23.5f));
            texture.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(23.6f-d)));
        }
        texture.Apply();
        rounded = Sprite.Create(texture,new Rect(0,0,48,48),Vector2.one*.5f,100,0,
            SpriteMeshType.FullRect,new Vector4(23,23,23,23));
        canvas = new GameObject("Match UI",typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scale = canvas.gameObject.AddComponent<CanvasScaler>();
        scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1440,900);
        scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        hud = Box(canvas.transform,"Live score",24,24,310,62,Edge,true).rectTransform;
        Box(hud,"Surface",1,1,308,60,Panel,true);
        Dot(hud,24,31,Cyan);
        Dot(hud,286,31,Pink);
        Label(hud,"PLAYER",34,0,62,62,14,Cyan);
        livePlayer = Label(hud,"00",99,0,46,62,27,Color.white);
        Label(hud,"–",148,0,14,62,17,Muted);
        liveEnemy = Label(hud,"00",165,0,46,62,27,Color.white);
        Label(hud,"AI",218,0,41,62,14,Pink);

        card = Box(canvas.transform,"Goal",0,0,580,174,Edge,true).rectTransform;
        card.anchorMax = card.anchorMin = new Vector2(.5f,0);
        card.pivot = new Vector2(.5f,0);
        result = card.gameObject.AddComponent<CanvasGroup>();
        Box(card,"Surface",1,1,578,172,Panel,true);
        accent=Box(card,"Accent",28,25,4,79,Cyan);
        subtitle = Label(card,"",51,18,220,29,17,Cyan,TextAnchor.MiddleLeft);
        title = Label(card,"",48,40,234,72,52,Color.white,TextAnchor.MiddleLeft);
        Box(card,"Divider",282,25,1,80,Edge);
        Label(card,"PLAYER",303,20,103,26,14,Cyan);
        Label(card,"AI",451,20,103,26,14,Pink);
        player = Label(card,"00",303,40,103,70,52,Cyan);
        enemy = Label(card,"00",451,40,103,70,52,Pink);
        Label(card,"–",407,40,44,68,28,Muted);
        Box(card,"Time track",28,119,524,3,Edge);
        fill = Box(card,"Remaining",28,119,524,3,Cyan);
        progress=fill.rectTransform;
        hint = Label(card,"",16,126,548,40,16,Muted);
        Hide();
    }

    RectTransform RectOf(Transform parent,string id,float x,float y,float w,float h)
    {
        var rect = new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.up;
        rect.anchoredPosition=new Vector2(x,-y);
        rect.sizeDelta=new Vector2(w,h);
        return rect;
    }

    Image Box(Transform parent,string id,float x,float y,float w,float h,Color color,bool round=false)
    {
        var img=RectOf(parent,id,x,y,w,h).gameObject.AddComponent<Image>();
        img.raycastTarget=false;
        img.color=color;
        if(round){ img.sprite=rounded; img.type=Image.Type.Sliced; }
        return img;
    }

    void Dot(Transform parent,float x,float y,Color color)
    {
        var mark=Box(parent,"Team",x,y,9,9,color).rectTransform;
        mark.pivot=Vector2.one*.5f;
        mark.localRotation=Quaternion.Euler(0,0,45);
    }

    Text Label(Transform parent,string value,float x,float y,float w,float h,int size,Color color,
        TextAnchor align=TextAnchor.MiddleCenter)
    {
        var text=RectOf(parent,"Label",x,y,w,h).gameObject.AddComponent<Text>();
        text.raycastTarget=false;
        text.font=font;
        text.fontSize=size;
        text.fontStyle=FontStyle.Bold;
        text.resizeTextForBestFit=true;
        text.resizeTextMinSize=10;
        text.resizeTextMaxSize=size;
        text.alignment=align;
        text.color=color;
        text.text=value;
        return text;
    }

    public void SetScore(int blue,int red)
    {
        player.text=livePlayer.text=blue.ToString("00");
        enemy.text=liveEnemy.text=red.ToString("00");
    }

    public void Show(bool won, bool deciding)
    {
        hud.gameObject.SetActive(false);
        card.gameObject.SetActive(true);
        accent.color=fill.color=subtitle.color=won?Cyan:Pink;
        subtitle.text=won?"玩家進球    +1":"對手進球    +1";
        title.text=won?"GOAL!":"AI GOAL";
        hint.text=won?"比賽暫停中    /    按空白鍵提前繼續":"準備重新發球";
        if (deciding) hint.text = won ? "決勝球    /    按空白鍵查看結果" : "決勝球    /    比賽結束";
        Animate(0,1);
    }

    public void ShowResult(bool won)
    {
        card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
        card.anchoredPosition = new Vector2(0,-87);
        result.alpha = 1;
        title.text = won ? "VICTORY" : "DEFEAT";
        subtitle.text = won ? "玩家獲勝" : "AI 獲勝";
        progress.sizeDelta = new Vector2(524, 3);
        hint.text = "R  再玩一局     /     M  返回主選單";
    }

    public void Animate(float weight,float left)
    {
        result.alpha=weight;
        card.anchoredPosition=new Vector2(0,36+32*weight);
        progress.sizeDelta=new Vector2(524*left,3);
    }

    public void Hide()
    {
        if(card)
        {
            card.gameObject.SetActive(false);
            card.anchorMin = card.anchorMax = new Vector2(.5f,0);
        }
        if(hud) hud.gameObject.SetActive(true);
    }

    void OnDestroy()
    {
        if(canvas) Destroy(canvas.gameObject);
        if(font) Destroy(font);
        if(rounded) Destroy(rounded);
        if(texture) Destroy(texture);
    }
}
