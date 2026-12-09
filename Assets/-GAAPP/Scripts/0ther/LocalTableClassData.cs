using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
/// Marks a property as local-only — it is persisted to the local JSON file
/// but excluded from all Google Sheets column headers and row uploads.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SheetIgnoreAttribute : Attribute { }


public interface IHasID
{
    string ID { get; }
 //   long LastUpdated { get; set; }
}




[Serializable]
public class URLsTableData : IHasID
{
  [JsonProperty("ID")]
  public string ID { get; set; }

  [JsonProperty("Names")]
  public List<string> Names { get; set; }

  [JsonProperty("URLs")]
  public List<string> URLs { get; set; }


}


[Serializable]
public class AdventuresTableData:IHasID
{
  [JsonProperty("ID")]
  public string ID { get; set; }

  [JsonProperty("Name")]
  public string Name { get; set; }
  [JsonProperty("Access")]
  public string Access { get; set; }
  
    [JsonProperty("ImageID")]
  public string ImageID { get; set; }


[JsonProperty("InfoTaskID")]
  public string InfoTaskID { get; set; }

  [JsonProperty("QURL")]
  public string QURL { get; set; }


    [JsonProperty("LastUpdated")]
  public long LastUpdated { get; set; }
     
  [SheetIgnore]
 [JsonProperty("DownLoaded")]
  public bool? DownLoaded { get; set; } = false;
  
  
  /// <summary>ID of the root task opened when the adventure starts. Empty means the legacy fallback (the adventure ID).</summary>
  [JsonProperty("Task")]
  public string Task { get; set; }

  /// <summary>Returns the root task ID, falling back to the adventure ID for adventures created before the Task field existed.</summary>
  public string GetRootTaskID() => string.IsNullOrWhiteSpace(Task) ? ID : Task;

     [JsonProperty("ToComplete")]
  public List<string>  ToComplete { get; set; }

  /// <summary>Runtime-only: stamped after fetch to track which Google Sheet this adventure was loaded from.</summary>

  public List<string> ColorTheme { get; set; }

  /// <summary>Tags used to search and filter adventures (Supabase text[] column "Tags").</summary>
  [JsonProperty("Tags")]
  public List<string> Tags { get; set; }
  
   [JsonProperty("Editers")]
  public List<string> Editers { get; set; }

    [JsonProperty("Owner")]
  public string Owner { get; set; }




}

[Serializable]
public class TasksTableData : IHasID
{
  [JsonProperty("ID")]
  public string ID { get; set; }

  [JsonProperty("Name")]
  public string Name { get; set; }

  [JsonProperty("Components")]
  public List<string> Components { get; set; }

  [JsonProperty("ToComplete")]
  public List<string> ToComplete { get; set; }

  [JsonProperty("Locks")]
  public List<string> Locks { get; set; } 

  /// <summary>Condition list (same format as Locks, with AND/OR). The task stays hidden until it is satisfied.</summary>
  [JsonProperty("Hidden")]
  public List<string> Hidden { get; set; }

  [JsonProperty("AdventureIDs")]
  public List<string> AdventureIDs { get; set; } 
   
     [JsonProperty("Editers")]
  public List<string> Editers { get; set; }

    [JsonProperty("Owner")]
  public string Owner { get; set; }



}

[Serializable]
[JsonObject(ItemNullValueHandling = NullValueHandling.Ignore)]
public class UsersTableData:IHasID
{
  [JsonProperty("ID")]
  public string ID { get; set; }

  [JsonProperty("Name")]
  public string Name { get; set; }
  
  [JsonProperty("ImageID")]
  public string ImageID { get; set; }

  [JsonProperty("Status")]
  public string Status { get; set; }

  /// <summary>Completed items, serialized as [["ID","Type","Timestamp"], ...].</summary>
  [JsonProperty("Completed")]
  public List<CompletedEntry> Completed { get; set; }

     
 [JsonProperty("GoogleAccessToken")]
  public string GoogleAccessToken { get; set; } 
        
 [JsonProperty("GoogleRefreshToken")]
  public string  GoogleRefreshToken { get; set; }

  // [JsonProperty("GoogleSheetID")]                
  // public string GoogleSheetID { get; set; } 
     
     
  //     [JsonProperty("GoogleImageFolderID")]                
  //   public string GoogleImageFolderID { get; set; } 
    

  // [JsonProperty("GoogleMasterFolderID")]                
  // public string GoogleMasterFolderID { get; set; } 
  //   [JsonProperty("GoogleImagesID")]                
  // public string GoogleImagesID { get; set; } 
  
   [JsonProperty("ProfileImageID")]                
  public string ProfileImageID { get; set; } 

 [JsonProperty("Email")]
 public string Email { get; set; } 

  
  [JsonProperty("ToUpload")]
  public List<string> ToUpload { get; set; }
 


}



#region Task Componests / TC

[Serializable]
public class TC_URLTableData:IHasID
{
  [JsonProperty("ID")]
  public string ID { get; set; }

  [JsonProperty("Lablel")]
  public string Lablel { get; set; }

  [JsonProperty("URL")]
  public string URL { get; set; }

  /// <summary>Default display chosen in edit mode. True = QR code, false = text button.</summary>
  [JsonProperty("ShowAsQR")]
  public bool ShowAsQR { get; set; }
   
     [JsonProperty("Editers")]
  public List<string> Editers { get; set; }

    [JsonProperty("Owner")]
  public string Owner { get; set; }




}

[Serializable]
public class TC_PasswordTableData:IHasID
{
    [JsonProperty("ID")]
    public string ID { get; set; }

    [JsonProperty("Tasks")]
    [JsonConverter(typeof(SingleOrArrayConverter<string>))]
    public List<string> Tasks { get; set; }
    [JsonProperty("Answer")]
    [JsonConverter(typeof(SingleOrArrayConverter<string>))]
    public List<string> Answer { get; set; }

    [JsonProperty("CapsSensitive")]
     public bool CapsSensitive { get; set; } 
     
      [JsonProperty("ContentType")]
    public string ContentType { get; set; }

    
    [JsonProperty("Cooldown")]
    public string Cooldown { get; set; }

       [JsonProperty("Editers")]
  public List<string> Editers { get; set; }

    [JsonProperty("Owner")]
  public string Owner { get; set; }


}


public class SingleOrArrayConverter<T> : JsonConverter
{
    public override bool CanConvert(Type objectType)
    {
        return objectType == typeof(List<T>);
    }

    public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
    {
        var token = JToken.Load(reader);

        if (token.Type == JTokenType.Array)
        {
            return token.ToObject<List<T>>();
        }

        // If it's a single value, wrap it in a list
        return new List<T> { token.ToObject<T>() };
    }

    public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
    {
        var list = (List<T>)value;

        if (list.Count == 1)
        {
            serializer.Serialize(writer, list[0]); // write as single value
        }
        else
        {
            serializer.Serialize(writer, list); // write as array
        }
    }
}


[Serializable]
public class TC_ImageTableData:IHasID
{
  [JsonProperty("ID")]
  public string ID { get; set; }

  [JsonProperty("ImageID")]
  public string ImageID { get; set; }

  // [JsonProperty("Created")]
  // public long Created { get; set; }

  [JsonProperty("Type")]
  public string Type { get; set; }
    
     [JsonProperty("Editers")]
  public List<string> Editers { get; set; }

    [JsonProperty("Owner")]
  public string Owner { get; set; }



  // [JsonProperty("LastUpdated")]
  // public long LastUpdated { get; set; }
}
[Serializable]
public class TC_DragNDropTableData:IHasID
{
  [JsonProperty("ID")]
  public string ID { get; set; }
 
  [JsonProperty("BoardImageID")]
  public string BoardImageID { get; set; }

  
  [JsonProperty("Magnets")]
  [JsonConverter(typeof(SingleOrArrayConverter<string>))]
   public List<string> Magnets { get; set; }

  [JsonProperty("PinIDs")]
  [JsonConverter(typeof(SingleOrArrayConverter<string>))]
   public List<string> PinIDs { get; set; }

     [JsonProperty("PinImageIDs")]
     [JsonConverter(typeof(SingleOrArrayConverter<string>))]
   public List<string> PinImageIDs { get; set; }

  
  [JsonProperty("Precisions")]
  [JsonConverter(typeof(SingleOrArrayConverter<string>))]
   public List<string> Precisions { get; set; }

  /// <summary>
  /// Per-point lock ("Type,ID"), aligned with PinIDs. Blank means always unlocked.
  /// </summary>
  [JsonProperty("Locks")]
  [JsonConverter(typeof(SingleOrArrayConverter<string>))]
   public List<string> Locks { get; set; }
 
  [JsonProperty("X")]
  [JsonConverter(typeof(SingleOrArrayConverter<float>))]
  public List<float> X { get; set; }

  [JsonProperty("Y")]
  [JsonConverter(typeof(SingleOrArrayConverter<float>))]
  public List<float> Y { get; set; }
    
     [JsonProperty("Editers")]
  public List<string> Editers { get; set; }

    [JsonProperty("Owner")]
  public string Owner { get; set; }


}


[Serializable]
public class TC_TextBoxTableData:IHasID
{
    [JsonProperty("ID")]
    public string ID { get; set; }

    [JsonProperty("Text")]
    public string Text { get; set; }

    [JsonProperty("Size")]
    public float Size { get; set; }
   [JsonProperty("Editers")]
  public List<string> Editers { get; set; }

    [JsonProperty("Owner")]
  public string Owner { get; set; }



}
[Serializable]
public class TC_LockTableData:IHasID
{
    [JsonProperty("ID")]
    public string ID { get; set; }

    [JsonProperty("Text")]
    public string Text { get; set; }
 
   [JsonProperty("Editers")]
  public List<string> Editers { get; set; }

    [JsonProperty("Owner")]
  public string Owner { get; set; }



}

[Serializable]
public class TC_NFCTableData:IHasID
{
  [JsonProperty("ID")]
  public string ID { get; set; }

      [JsonProperty("NFC")]
     [JsonConverter(typeof(SingleOrArrayConverter<string>))]
   public List<string> NFC { get; set; }

      [JsonProperty("Editers")]
  public List<string> Editers { get; set; }

    [JsonProperty("Owner")]
  public string Owner { get; set; }



}











[Serializable]
public class SlideshowCollection
{
    public List<SlideshowData> slideshows = new List<SlideshowData>();
}

[Serializable]
public class SlideshowData
{
    public string ID;
    public bool loop = true;
    public List<SlideData> slides = new List<SlideData>();
}

[Serializable]
public class SlideData
{
    public string page;
    public string adventureId;
    public bool showQR;
    public float duration = 2f;
}




#endregion

