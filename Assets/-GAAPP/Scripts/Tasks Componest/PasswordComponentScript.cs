using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PasswordComponentScript : MonoBehaviour, InTaskComponent
{
      public NotificationManager notificationManager;
    public Local localDataBase;
   public TaskComponentScript taskComponentScript;
    public GameObject AnswerG;
    public TMP_InputField Answer_TMP;
    public GameObject PasswordG;
    public TMP_InputField Password_TMP;
    public GameObject editBar;
    public GameObject submit;
     public GameObject incorrect;
     public GameObject correct;
    public TMP_InputField ID_TMP;
    public bool iscompleted;
     public bool list;
      public bool editing;
     public float cooldown =0.5f;
     public TMP_Text timer;
       public GameObject AnswerO;
          public List<string> answerList = new List<string>();
       public GameObject ListContain;
     public GameObject liston;
     public GameObject listoff;
      public GameObject capsSensitiveon;
      public GameObject capsSensitiveoff;
      public GameObject exacteoff;
      public GameObject exacteon;
       public GameObject inputO;
        public GameObject ContentTypeon;
     public GameObject ContentTypeoff;
     public bool capsSensitive;
     public bool info;
     public String ContentType ;
public string ID ;
  
    public void EditOn()
    {

       editing=true;
  if (list)
    {
      ListContain.SetActive(true); 
      inputO.SetActive(false);
    }

        AnswerG.SetActive(true);
        PasswordG.SetActive(false);
        editBar.SetActive(true);
         submit.SetActive(false);
        
    }
    public void EditOff()
    {
        editing=false;
    if (list)
    {
      ListContain.SetActive(false); 
      inputO.SetActive(true);
    }
        
        if (iscompleted)
        {
        AnswerG.SetActive(false);
        correct.SetActive(true);
        editBar.SetActive(false);
       
        }
        else
        {
        AnswerG.SetActive(false);
        PasswordG.SetActive(true);
        editBar.SetActive(false);
        submit.SetActive(true);
        }
       

    }


    public void Delete()
    {
      localDataBase.TC_Password_Delete(ID);
      
    }

    /// <summary>Detaches this Password component from the active task without deleting its data.</summary>
    public void Remove()
    {
        localDataBase.TC_Password_Delete_in_Task(ID);
    }


    public void Submit()   
    {
    Answer_TMP.contentType = TMP_InputField.ContentType.DecimalNumber;
          string userinput = Password_TMP.text.TrimEnd();
           string Answer = Answer_TMP.text;


  if (list)
        {
          foreach(string s in answerList)
      {
 if (!capsSensitive)
        {
            userinput = userinput.ToLower();
          Answer = s.ToLower();
        }
        else
        {
          Answer =s;
        }


     
          if(Answer == userinput)
        {
           complete();
             return;
        }




      }
           
      
              incorrect.SetActive(true);
               StartCoroutine(Delay());
            return;
        
        }


           print(userinput);
        if (!capsSensitive)
        {
            userinput = userinput.ToLower();
            Answer = Answer.ToLower();
        }
         print(userinput);
    if (ContentType=="DecimalNumber")
    {
    

string[] parts = Answer.Split('-');
float min = float.Parse(parts[0]);
float max = float.Parse(parts[1]);

float input = float.Parse(userinput);

if (input >= min && input <= max)
{
  complete();
   return;
}

 
      
    }
else{
        if (Answer == userinput)
        {
            complete();
            return;
        }
      
}
       
       
              incorrect.SetActive(true);
               StartCoroutine(Delay());
        

        
    }



   public void Exacttrue()
    {
        if (!editing)
        {

          notificationManager.String("The input must match the answer exactly - No additional spaces, s' etc.");
            return;
        }
     
exacteoff.SetActive(false); 
exacteon.SetActive(true);
      if(!capsSensitive)
      capsSensitivetrue();
        if(list)
      listFalse();

    }

       public void Exactfalse()
    {
        if (!editing||info)
        {

          notificationManager.String("info");
            return;
        }
      
exacteoff.SetActive(true); 
exacteon.SetActive(false);

    }

     public void capsSensitivetrue()
    {
        if (!editing)
        {

          notificationManager.String("info");
            return;
        }
       
        capsSensitive=true;
capsSensitiveon.SetActive(true); 
capsSensitiveoff.SetActive(false);
 localDataBase.TC_Password_Push_capsSensitive(this);
if(!list){
 if(!exacteon.active)
        Exacttrue();
        localDataBase.TC_Password_Push_capsSensitive(this);

    }
    }
         public void capsSensitivefalse()
    {
        if (!editing)
        {

          notificationManager.String("The input will be accepted whether capitalized or not.");
            return;
        }
   
        capsSensitive=false;
         localDataBase.TC_Password_Push_capsSensitive(this);
capsSensitiveon.SetActive(false); 
capsSensitiveoff.SetActive(true);
   if(exacteon.active)
        Exactfalse();

    }


     public void ContentTypetrue()
    {
                if (!editing)
                {
                   notificationManager.String("stander text input no ranges like 1-10");
               
                
                    return;
                }
                Password_TMP.contentType = TMP_InputField.ContentType.DecimalNumber;
                ContentType="DecimalNumber";
                capsSensitive=false;

        ContentTypeon.SetActive(true);
        ContentTypeoff.SetActive(false);
        localDataBase.TC_Password_Push_ContentType(this);

    }




         public void ContentTypefalse()
    {
                if (!editing)
                {
 notificationManager.String("answer can range like 1-10");
               
                    return;
                }
            Password_TMP.contentType = TMP_InputField.ContentType.Standard;
              ContentType="";  
        ContentTypeon.SetActive(false);
        ContentTypeoff.SetActive(true); 
         localDataBase.TC_Password_Push_ContentType(this);
        

    }






  public void listTrue()
    {
        if (!editing)
        {
 notificationManager.String("Inactive: has more then one way to answer");
      
            return;
        }
        list=true;
    if (answerList.Count==0)
    {
    
      AddToList();
      AddToList();
    }
    localDataBase.TC_Password_Push_AnswerList(this);
ListContain.SetActive(true); 
inputO.SetActive(false);
liston.SetActive(true); 
listoff.SetActive(false);
if(exacteon.active)
        Exactfalse();

    }
      public void listFalse()
    {
          if (!editing)
        {

            notificationManager.String("Active: has more then one way to answer");
            return;
        }
        list=false;
        localDataBase.TC_Password_Push_Answer(this);
ListContain.SetActive(false);
inputO.SetActive(true);
liston.SetActive(false); 
listoff.SetActive(true);
    }




public void AddToList()
  {
         
                GameObject go = Instantiate(AnswerO,ListContain.transform);
             answerList.Add("");

            
  }
  public void DestroyGameObject(GameObject G)
  {

    answerList.RemoveAt(G.transform.GetSiblingIndex()-2);

   Destroy(G);
  }


public void InstantList()
  {
     foreach (string s in answerList)
            {
              
                GameObject go = Instantiate(AnswerO, ListContain.transform);
               go.GetComponent<TMP_InputField>().text = s;
            }
  }


  public void updateList(GameObject G)
  {

answerList[G.transform.GetSiblingIndex()-2] = G.GetComponent<TMP_InputField>().text;
  localDataBase.TC_Password_Push_AnswerList(this);
  }





  public void completed()
    {
      
         submit.SetActive(false);
         PasswordG.SetActive(false);
         correct.SetActive(true);
       
         iscompleted=true;
    }

      public void complete()
    {
         completed();
       //  notificationManager.String("completed Password");
         print("completed Password_TMP");
         localDataBase.User_completed_Push("Password" ,ID);
         localDataBase.ToCompleteTaskChecker(localDataBase.Task_Pull(localDataBase.activeTaskID));
    }

private IEnumerator Delay()
{
    yield return new WaitForSeconds(cooldown);
     incorrect.SetActive(false);
     
}




  string InTaskComponent.GetID()
    {
         return ID;
    }
}

  
