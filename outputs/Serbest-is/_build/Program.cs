using System; using System.IO; using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;
class P {
  static void Log(string s){ Console.WriteLine(DateTime.Now.ToString("HH:mm:ss ")+s); Console.Out.Flush(); }
  [STAThread] static int Main(string[] a){
    string outDir=a[0]; SldWorks sw=null;
    try{
      sw=(SldWorks)Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application"));
      sw.Visible=true; sw.FrameState=(int)swWindowState_e.swWindowMaximized; Log("SW "+sw.RevisionNumber());
      int bgApp=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance);
      int bgCol=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground);
      sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,(int)swColorsBackgroundAppearance_e.swColorsBackgroundAppearance_Plain);
      sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,0xFFFFFF);
      try{
        for(int i=1;i<a.Length;i+=2){
          string path=a[i], name=a[i+1]; int e=0,w=0;
          var m=(ModelDoc2)sw.OpenDoc6(path,(int)swDocumentTypes_e.swDocPART,(int)(swOpenDocOptions_e.swOpenDocOptions_Silent|swOpenDocOptions_e.swOpenDocOptions_ReadOnly),"",ref e,ref w);
          if(m==null){Log("OPEN FAIL "+path+" e="+e);continue;}
          m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,true);
          m.ForceRebuild3(false);
          var v=(ModelView)m.ActiveView; v.DisplayMode=(int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges;
          string[] views={"*Isometric","*Trimetric"}; 
          for(int k=0;k<views.Length;k++){
            m.ShowNamedView2(views[k],-1); m.ViewZoomtofit2(); m.GraphicsRedraw2();
            string bmp=Path.Combine(outDir,name+"_"+(k+1)+".bmp");
            bool ok=m.SaveBMP(bmp,1600,1200); Log(name+" "+views[k]+" "+ok);
          }
          sw.CloseDoc(m.GetTitle());
        }
      } finally {
        sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,bgApp);
        sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,bgCol);
      }
      return 0;
    } catch(Exception ex){ Log("ERR "+ex); return 1; }
    finally { if(sw!=null){ try{ sw.CloseAllDocuments(true); sw.ExitApp(); }catch{} } }
  }
}
