using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class RingMenu : MonoBehaviour
{
    const string VolumeKey = "TNDA.Volume";
    const string ShakeKey = "TNDA.Shake";
    public static float Volume => PlayerPrefs.GetFloat(VolumeKey,1f);
    public static bool ShakeEnabled => PlayerPrefs.GetInt(ShakeKey,1)!=0;
    public GameObject[] pages;
    public Button start, settings, quit, arena, second, third, stagesBack, toggle, optionsBack;
    public Slider volume;
    public Text percentage, state, heading, section;
    public RectTransform title;
    Font chinese, display;
    int page;
    bool loading;
    RingAudio cues;

    void Awake()
    {
        Time.timeScale=1;
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        chinese=Font.CreateDynamicFontFromOSFont(
            new[]{"Microsoft JhengHei","Microsoft YaHei","PingFang TC","Noto Sans CJK TC","Arial"},36);
        display=Font.CreateDynamicFontFromOSFont(new[]{"Arial Black","Arial","DejaVu Sans"},100);
        foreach(var text in GetComponentsInChildren<Text>(true))
            text.font=text.transform.IsChildOf(title) ? display : chinese;
        cues=gameObject.AddComponent<RingAudio>();
        start.onClick.AddListener(()=>Open(1));
        settings.onClick.AddListener(()=>Open(2));
        quit.onClick.AddListener(Quit);
        arena.onClick.AddListener(()=>Play(RingBattleBootstrap.First));
        second.onClick.AddListener(()=>Play(RingBattleBootstrap.Second));
        third.onClick.AddListener(()=>Play(RingBattleBootstrap.Third));
        stagesBack.onClick.AddListener(()=>Open(0));
        optionsBack.onClick.AddListener(()=>Open(0));
        toggle.onClick.AddListener(()=>{
            PlayerPrefs.SetInt(ShakeKey,ShakeEnabled?0:1);
            Refresh();
            cues.Play(RingAudio.Cue.Paddle);
        });
        volume.SetValueWithoutNotify(Mathf.RoundToInt(Volume*20));
        volume.onValueChanged.AddListener(value=>{
            PlayerPrefs.SetFloat(VolumeKey,value/20f);
            Refresh();
            cues.Play(RingAudio.Cue.Wall);
        });
        Refresh();
    }

    void Start() => Open(0);

    void Refresh()
    {
        percentage.text=Mathf.RoundToInt(Volume*100)+"%";
        state.text=ShakeEnabled?"開啟":"關閉";
    }

    void Update()
    {
        if (loading) return;
        if (page!=0 && Input.GetKeyDown(KeyCode.Escape)) Open(0);
        if (!EventSystem.current.currentSelectedGameObject &&
            (Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.UpArrow)))
            SelectFirst();
    }

    void SelectFirst()
    {
        Selectable first=page==2 ? (Selectable)volume : page==1 ? arena : start;
        EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    void Open(int next)
    {
        if (loading) return;
        if(page==2) PlayerPrefs.Save();
        if(page!=next) cues.Play(RingAudio.Cue.Paddle);
        page=next;
        for(int i=0;i<pages.Length;i++)pages[i].SetActive(i==page);
        heading.text=page==0?"主選單":page==1?"選擇關卡":"設定";
        section.text=page==0?"MAIN MENU":page==1?"STAGE SELECT":"SETTINGS";
        SelectFirst();
    }

    void Play(string path)
    {
        if(loading)return;
        loading=true;
        SceneManager.LoadSceneAsync(path);
    }

    public static void ReturnToMenu()
    {
        Time.timeScale=1;
        SceneManager.LoadScene("Assets/Scenes/MainMenu.unity");
    }

    void Quit()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }

    void OnDestroy()
    {
        if(chinese) Destroy(chinese);
        if(display) Destroy(display);
    }
}
