using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run only in an isolated Unity project; custom copy stays on the test instance.
[InitializeOnLoad]
public static class WelcomeSignatureValidation
{
    const string Key="WelcomeSignatureValidation.Active";
    const string Path="Assets/Prefabs/UI/WelcomeLetterPanel.prefab";
    static JourneyWelcomeLetterView letter;
    static string authored;
    static int step;
    static WelcomeSignatureValidation(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        try
        {
            if(!Application.isBatchMode)throw new Exception("Use isolated batch QA only.");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            SessionState.SetBool(Key,true);EditorApplication.EnterPlaymode();
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(step==0)
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Path);
                authored=prefab.GetComponent<JourneyWelcomeLetterView>().signature.text;
                Require(authored=="——from.浮生六阶","Current authored signature missing.");
                letter=UnityEngine.Object.Instantiate(prefab).GetComponent<JourneyWelcomeLetterView>();
                Time.timeScale=0;letter.Present("林小满",()=>{});step=1;
            }
            else if(step==1)
            {
                Require(letter.signature.text==authored,"First opening overwrote authored signature.");
                Require(letter.recipient.text.Contains("林小满")&&letter.message.text.Contains("林小满"),"Player name not filled.");
                letter.signature.text="——from.自定义署名";
                letter.Present("陈小雨",()=>{});step=2;
            }
            else
            {
                Require(letter.signature.text=="——from.自定义署名","Reopening overwrote custom TMP signature.");
                Require(letter.recipient.text.Contains("陈小雨")&&letter.message.text.Contains("陈小雨"),"Reopening retained previous player name.");
                Finish(true,"WELCOME SIGNATURE VALIDATION PASSED: actual prefab signature retained; custom TMP text retained on reopening; recipient and body still update with player names while paused.");
            }
        }
        catch(Exception e){Finish(false,e.ToString());}
    }
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    static void Finish(bool success,string message)
    {
        SessionState.SetBool(Key,false);File.WriteAllText("WelcomeSignatureValidation.txt",message);
        Debug.Log(message);EditorApplication.Exit(success?0:1);
    }
}
