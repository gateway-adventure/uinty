using System;
using UnityEngine;

public interface InTaskComponent
{

    string GetID ();
  void EditOn();
  void EditOff();

  void Delete();

  /// <summary>Detaches the component from the active task without deleting its data.</summary>
  void Remove();
    

    
 }