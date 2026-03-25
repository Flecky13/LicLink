// $License: NOLICENSE
//--------------------------------------------------------------------------------
/**
  @file $relPath
  @copyright $copyright
  @author markus.olbring
*/

//--------------------------------------------------------------------------------
// Libraries used (#uses)

//--------------------------------------------------------------------------------
// Variables and Constants

//--------------------------------------------------------------------------------
/**
*/
main(string BACnetDriver, string newName, int newInstance, int entry, int newNetwork, int newRouting, string LanGUID, string EntryIP, string EntryUDP)
{
    string GUID = "{" + LanGUID + "}"; // Klammern hinzufügen
	string sekInfo = "/IP:" + EntryIP + " /UDP:" + EntryUDP;
    DebugN("BACnetDriver  : ", BACnetDriver);
    DebugN("newName  : ", newName);
    DebugN("newInstance  : ", newInstance);
    DebugN("entry  : ", entry);
    DebugN("newNetwork  : ", newNetwork);
    DebugN("newRouting  : ", newRouting);
    DebugN("LanGUID  : ", GUID); // Jetzt mit Klammern		  

  // Name des BACnet-Treibersat zb: "GmsBacnetDriver_1"
  string treiberName = BACnetDriver;  
  // WorkstationInstance  
  string ReadInstanceProperty = treiberName + ".Configuration.WorkstationInstance:_online.._value";
  string WriteInstanceProperty = treiberName + ".Configuration.WorkstationInstance:_original.._value";
  // WorkstationName 
  string ReadNameProperty = treiberName + ".Configuration.WorkstationName:_online.._value";
  string WriteNameProperty = treiberName + ".Configuration.WorkstationName:_original.._value";
  // NetworkNumber
  string ReadNetworkProperty = treiberName + ".BBS.Port_Table.Entries.Dnet:_online.._value";
  string WriteNetworkProperty = treiberName + ".BBS.Port_Table.Entries.Dnet:_original.._value";
  // Routen -Id
  string ReadRoutingProperty = treiberName + ".BBS.Port_Table.Entries.RouteID:_online.._value";
  string WriteRoutingProperty = treiberName + ".BBS.Port_Table.Entries.RouteID:_original.._value";

  // Routen -Id
  string ReadSecInfos = treiberName + ".BBS.Port_Table.Entries.Secondary_Info:_online.._value";
  string WriteSecInfos = treiberName + ".BBS.Port_Table.Entries.Secondary_Info:_original.._value";

  // NIC
  string ReadNic = treiberName + ".BBS.Port_Table.Entries.Nic:_online.._value";
  string WriteNic = treiberName + ".BBS.Port_Table.Entries.Nic:_original.._value";

 // ############# Workstation Instance ########################
  int readInstance;
  dpGet(ReadInstanceProperty, readInstance); // Aktuelle InstanceNummer Auslesen
  DebugN("Alte InstanceNummer: ", readInstance); 
  dpSet(WriteInstanceProperty, newInstance); // Neue InstanceNummer Schreiben
  dpGet(ReadInstanceProperty, readInstance); // Neue InstanceNummer Auslesen
  DebugN("Neue InstanceNummer: ", readInstance);
 
  // ############# Workstation Name ########################
  string readName;
  dpGet(ReadNameProperty, readName); // Aktuelle Workstation Name Auslesen
  DebugN("Alte Workstation Name: ", readName); 
  dpSet(WriteNameProperty, newName); // Neue Workstation Name Schreiben
  dpGet(ReadNameProperty, readName); // Neue Workstation Name Auslesen
  DebugN("Neue Workstation Name: ", readName);
  
 // ############# NetworkNumber ########################
  dyn_int readNetwork;
  dpGet(ReadNetworkProperty, readNetwork);
  DebugN("Alte NetworkNummer: ", readNetwork);
  readNetwork[entry] = newNetwork;
  dpSet(WriteNetworkProperty, readNetwork);
  dpGet(ReadNetworkProperty, readNetwork);
  DebugN("Neue NetworkNummer: ", readNetwork);

  // ############# RouteID ########################
  dyn_int readRouting;
  dpGet(ReadRoutingProperty, readRouting);
  DebugN("Alte RouteID: ", readRouting);
  readRouting[entry]=newRouting;
  dpSet(WriteRoutingProperty, readRouting);
  dpGet(ReadRoutingProperty, readRouting);
  DebugN("Neue RouteID: ", readRouting);
  
  // ############# NIC ########################   {193C024C-ECC0-4F2E-84D8-4157CCD89963}
  dyn_string Nic;
  string NicID = GUID;
  dpGet(ReadNic, Nic);
  DebugN("Alte Nic: ", Nic);
  Nic[entry]=NicID;
  dpSet(WriteNic, Nic);
  dpGet(ReadNic, Nic);
  DebugN("Neue Nic: ", Nic);  
  
  // ############# Secondary_Info ########################
  dyn_string Secondary_Info;
  dpGet(ReadSecInfos, Secondary_Info);
  DebugN("Alte Sec Infos: ", Secondary_Info);
  Secondary_Info[entry]=sekInfo;
  dpSet(WriteSecInfos, Secondary_Info);
  dpGet(ReadSecInfos, Secondary_Info);
  DebugN("Neue Sec Infos: ", Secondary_Info);
    
}
