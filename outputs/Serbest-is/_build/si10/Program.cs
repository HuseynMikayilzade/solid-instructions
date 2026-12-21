// Sİ 10 — models for virtual machining (CAM itself not licensed here):
//  frez  : milling variant 8, 10 mm contour plate. Instructor contour method (Sİ 1): full circles + lines -> Trim -> Sketch Fillet R15 ->
//          relations + Smart Dimensions (fully defined) -> Boss-Extrude1 Blind 10
//  torna : turning variant 1, shaft 110 mm. Half longitudinal profile with centerline (as on the instructor's sketch) -> Revolve1
// usage: si10.exe frez|torna <outDir> <shotDir>
using System; using System.IO; using System.Linq; using System.Collections.Generic;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst;

class B {
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
  struct RECT{ public int L,T,R,B; }
  static SldWorks sw; static ModelDoc2 m; static SketchManager sk; const double MM=0.001;
  static void Log(string s){ Console.WriteLine(DateTime.Now.ToString("HH:mm:ss ")+s); Console.Out.Flush(); }
  static bool Bmp(string f){ var v=(ModelView)m.ActiveView; RECT r; GetClientRect(new IntPtr(v.GetViewHWndx64()),out r); return m.SaveBMP(f,r.R-r.L,r.B-r.T); }
  static Sketch Act()=> (Sketch)sk.ActiveSketch;
  static string St()=> ((swConstrainedStatus_e)Act().GetConstrainedStatus()).ToString();
  static List<SketchSegment> Segs(){ var r=new List<SketchSegment>(); var o=(object[])Act().GetSketchSegments(); if(o!=null) foreach(var x in o) r.Add((SketchSegment)x); return r; }
  static SketchArc FindArc(double cx,double cy,double rr){
    foreach(var s in Segs()){ if(s.ConstructionGeometry || s.GetType()!=(int)swSketchSegments_e.swSketchARC) continue;
      var a=(SketchArc)s; var c=(SketchPoint)a.GetCenterPoint2();
      if(Math.Abs(c.X-cx*MM)<1e-5 && Math.Abs(c.Y-cy*MM)<1e-5 && Math.Abs(a.GetRadius()-rr*MM)<1e-5) return a; }
    Log($"  !arc not found c=({cx},{cy}) r={rr}"); return null; }
  static SketchLine FindLine(double mx,double my){ SketchLine best=null; double bd=1e9;
    foreach(var s in Segs()){ if(s.ConstructionGeometry || s.GetType()!=(int)swSketchSegments_e.swSketchLINE) continue;
      var l=(SketchLine)s; var p=(SketchPoint)l.GetStartPoint2(); var q=(SketchPoint)l.GetEndPoint2();
      double d=Math.Pow((p.X+q.X)/2-mx*MM,2)+Math.Pow((p.Y+q.Y)/2-my*MM,2); if(d<bd){bd=d;best=l;} } return best; }
  static SketchPoint Near(object s,double x,double y){ SketchPoint a,b;
    if(s is SketchLine l){ a=(SketchPoint)l.GetStartPoint2(); b=(SketchPoint)l.GetEndPoint2(); } else { var c=(SketchArc)s; a=(SketchPoint)c.GetStartPoint2(); b=(SketchPoint)c.GetEndPoint2(); }
    double da=Math.Pow(a.X-x*MM,2)+Math.Pow(a.Y-y*MM,2), db=Math.Pow(b.X-x*MM,2)+Math.Pow(b.Y-y*MM,2); return da<=db?a:b; }
  static SketchPoint Ctr(object s)=> (SketchPoint)((SketchArc)s).GetCenterPoint2();
  static void Sel(object e){ bool ok = e is SketchPoint p ? p.Select4(true,null) : ((SketchSegment)e).Select4(true,null); if(!ok) Log("  !select failed"); }
  static void SelOrigin(){ if(!m.Extension.SelectByID2("Point1@Origin","EXTSKETCHPOINT",0,0,0,true,0,null,0)) Log("  !origin select failed"); }
  static void Rel(string c, params object[] e){ m.ClearSelection2(true); foreach(var x in e){ if(x is string s && s=="ORIGIN") SelOrigin(); else Sel(x);} m.SketchAddConstraints(c); m.ClearSelection2(true); if(St()=="swOverConstrained") Log("  OVER after "+c); }
  static string Id(SketchPoint p){ var i=(int[])p.GetID(); return i[0]+":"+i[1]; }
  static void Join(object s1,object s2,double x,double y,bool tangent=true){ var p=Near(s1,x,y); var q=Near(s2,x,y);
    if(Id(p)!=Id(q)) Rel("sgMERGEPOINTS",p,q); if(tangent) Rel("sgTANGENT",s1,s2); }
  static void Set(DisplayDimension d,double v,string tag){ if(d==null){ Log("  !dimension null "+tag); return; } ((Dimension)d.GetDimension2(0)).SetSystemValue3(v*MM,(int)swSetValueInConfiguration_e.swSetValue_InThisConfiguration,null); m.ClearSelection2(true); if(St()=="swOverConstrained") Log("  OVER after dim "+tag); }
  static void DimR(object s,double v,double tx,double ty){ m.ClearSelection2(true); Sel(s); Set((DisplayDimension)m.AddDimension2(tx*MM,ty*MM,0),v,"R/D"+v); }
  static void DimH(object a,object b,double v,double tx,double ty){ m.ClearSelection2(true); Sel(a); Sel(b); Set((DisplayDimension)m.AddHorizontalDimension2(tx*MM,ty*MM,0),v,"H"+v); }
  static void DimV(object a,object b,double v,double tx,double ty){ m.ClearSelection2(true); Sel(a); Sel(b); Set((DisplayDimension)m.AddVerticalDimension2(tx*MM,ty*MM,0),v,"V"+v); }
  static void DimD(SketchSegment axis, SketchSegment line, double dia, double tx, double ty){
    m.ClearSelection2(true); Sel(axis); Sel(line); int err=0;
    var d=(DisplayDimension)m.Extension.AddSpecificDimension(tx*MM,ty*MM,0,(int)swDimensionType_e.swDiametricLinearDimension,ref err);
    if(d==null){ Log($"  !diam dim null Ø{dia} err={err}"); return; }
    ((Dimension)d.GetDimension2(0)).SetSystemValue3(dia*MM,(int)swSetValueInConfiguration_e.swSetValue_InThisConfiguration,null);
    m.ClearSelection2(true); if(!d.Diametric) Log("  !not diametric Ø"+dia); if(St()=="swOverConstrained") Log("  OVER after Ø"+dia); }
  static void Trim(double x,double y,string what){ int n0=Segs().Count; m.ClearSelection2(true);
    bool sel=m.Extension.SelectByID2("","SKETCHSEGMENT",x*MM,y*MM,0,false,0,null,0);
    var so=((SelectionMgr)m.SelectionManager).GetSelectedObject6(1,-1); string ty=so is SketchArc ? "arc" : so is SketchLine ? "line" : so?.GetType().Name??"none";
    bool ok=sk.SketchTrim((int)swSketchTrimChoice_e.swSketchTrimClosest,x*MM,y*MM,0);
    if(!ok){ m.ClearSelection2(true); ok=sk.SketchTrim((int)swSketchTrimChoice_e.swSketchTrimClosest,x*MM,y*MM,0); }
    Log($"  trim {what}: sel={sel}({ty}) {ok} segs {n0}->{Segs().Count}"); m.ClearSelection2(true); }
  static void SplitDel(double cx,double cy,double r,double x1,double y1,double x2,double y2,double px,double py,string what){
    int n0=Segs().Count; m.ClearSelection2(true);
    var circ=Segs().FirstOrDefault(g=>!g.ConstructionGeometry && g is SketchArc a0 && a0.IsCircle()==1 && Math.Abs(((SketchPoint)a0.GetCenterPoint2()).X-cx*MM)<1e-6 && Math.Abs(((SketchPoint)a0.GetCenterPoint2()).Y-cy*MM)<1e-6 && Math.Abs(a0.GetRadius()-r*MM)<1e-6);
    if(circ!=null) circ.Select4(false,null);
    var res=sk.SplitClosedSegment(x1*MM,y1*MM,0,x2*MM,y2*MM,0); m.ClearSelection2(true);
    SketchArc inner=null; foreach(var g in Segs()){ if(g.ConstructionGeometry||!(g is SketchArc a)) continue; var c=(SketchPoint)a.GetCenterPoint2();
      if(Math.Abs(c.X-cx*MM)>1e-6||Math.Abs(c.Y-cy*MM)>1e-6||Math.Abs(a.GetRadius()-r*MM)>1e-6||a.IsCircle()==1) continue;
      // the arc that contains the pick point
      double ang=Math.Atan2(py-cy,px-cx); var s0=(SketchPoint)a.GetStartPoint2(); var e0=(SketchPoint)a.GetEndPoint2();
      double as_=Math.Atan2(s0.Y/MM-cy,s0.X/MM-cx), ae=Math.Atan2(e0.Y/MM-cy,e0.X/MM-cx);
      double Norm(double t){ while(t<0) t+=2*Math.PI; while(t>=2*Math.PI) t-=2*Math.PI; return t; }
      bool ccw=((SketchArc)a).GetRotationDir()==1; double span=ccw?Norm(ae-as_):Norm(as_-ae), off=ccw?Norm(ang-as_):Norm(as_-ang);
      if(off<span) inner=a; }
    bool del=false; if(inner!=null){ ((SketchSegment)inner).Select4(false,null); del=m.Extension.DeleteSelection2(0); }
    Log($"  split+delete {what}: split={(res!=null)} inner={(inner!=null)} deleted={del} segs {n0}->{Segs().Count}"); m.ClearSelection2(true); }
  static Feature PlaneByIndex(int idx){ int n=0; var f=(Feature)m.FirstFeature(); while(f!=null){ if(f.GetTypeName2()=="RefPlane"){ n++; if(n==idx) return f; } f=(Feature)f.GetNextFeature(); } return null; }
  static void Shot(string file,string view,bool hide=false){ if(hide) m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,true);
    m.ShowNamedView2(view,-1); m.ViewZoomtofit2(); m.GraphicsRedraw2(); Log("  shot "+Path.GetFileName(file)+" "+Bmp(file));
    if(hide) m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,false); }

  static int bgApp=-1,bgCol=-1; static bool inputDim=false; static double anim=-1;
  static void Start(){
    if(System.Diagnostics.Process.GetProcessesByName("SLDWORKS").Length>0) throw new Exception("SOLIDWORKS is already running - close it first");
    sw=(SldWorks)Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application"));
    sw.Visible=true; sw.FrameState=(int)swWindowState_e.swWindowMaximized; sw.UserControl=false; Log("Start SW rev "+sw.RevisionNumber());
    inputDim=sw.GetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate); sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate,false);
    bgApp=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance);
    bgCol=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground);
    sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,(int)swColorsBackgroundAppearance_e.swColorsBackgroundAppearance_Plain);
    sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,0xFFFFFF);
    anim=sw.GetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed); sw.SetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed,0); }
  static void Stop(){ if(sw==null) return; try{
      sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate,inputDim);
      if(bgApp>=0){ sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,bgApp); sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,bgCol); }
      if(anim>=0) sw.SetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed,anim);
      sw.CloseAllDocuments(true); sw.ExitApp(); }catch{} }

  [STAThread] static int Main(string[] a){
    try{ Start(); return a[0]=="frez" ? Frez(a[1],a[2]) : Torna(a[1],a[2]); }
    catch(Exception ex){ Log("ERR "+ex); return 1; } finally{ Stop(); } }

  static void NewPart(){ string tpl=sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
    if(string.IsNullOrEmpty(tpl)||!File.Exists(tpl)) tpl=sw.GetDocumentTemplate((int)swDocumentTypes_e.swDocPART,"",0,0,0);
    m=(ModelDoc2)sw.NewDocument(tpl,0,0,0); sk=m.SketchManager;
    m.Extension.SetUserPreferenceInteger((int)swUserPreferenceIntegerValue_e.swUnitSystem,0,(int)swUnitSystem_e.swUnitSystem_MMGS);
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewSketchRelations,0,false); }

  static int Finish(string name,string outDir,string shotDir,string pre,double vExp){
    outDir=Path.GetFullPath(outDir); Directory.CreateDirectory(outDir); int er=0,wr=0;
    string sldprt=Path.Combine(outDir,name+".SLDPRT"), step=Path.Combine(outDir,name+".STEP");
    string cfg=((Configuration)m.GetActiveConfiguration()).Name;
    ((PartDoc)m).SetMaterialPropertyName2(cfg,@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\lang\english\sldmaterials\solidworks materials.sldmat","Plain Carbon Steel");
    bool rb=m.ForceRebuild3(false); ((ModelView)m.ActiveView).DisplayMode=(int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges;
    var bodies=(object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,true); var box=(double[])((PartDoc)m).GetPartBox(true); var mp=(MassProperty)m.Extension.CreateMassProperty();
    Log($"rebuild={rb} bodies={bodies?.Length} box=({(box[3]-box[0])/MM:F2} x {(box[4]-box[1])/MM:F2} x {(box[5]-box[2])/MM:F2}) vol={mp.Volume*1e9:F1} mm3 (expected {vExp:F1})");
    { var f=(Feature)m.FirstFeature(); var names=new List<string>(); while(f!=null){ names.Add(f.Name); f=(Feature)f.GetNextFeature(); } Log("tree: "+string.Join(", ",names.Skip(Math.Max(0,names.FindIndex(x=>x=="Origin"))))); }
    Shot(Path.Combine(shotDir,pre+"_1.bmp"),"*Isometric",true); Shot(Path.Combine(shotDir,pre+"_2.bmp"),"*Trimetric",true);
    m.ShowNamedView2("*Isometric",-1); m.ViewZoomtofit2();
    Log("SaveAs SLDPRT "+m.Extension.SaveAs3(sldprt,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent,null,null,ref er,ref wr)+$" e={er} w={wr}");
    Log("SaveAs STEP "+m.Extension.SaveAs3(step,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent|(int)swSaveAsOptions_e.swSaveAsOptions_Copy,null,null,ref er,ref wr)+$" e={er} w={wr}");
    sw.CloseDoc(m.GetTitle());
    var r=(ModelDoc2)sw.OpenDoc6(sldprt,(int)swDocumentTypes_e.swDocPART,(int)swOpenDocOptions_e.swOpenDocOptions_Silent,"",ref er,ref wr);
    bool rb2=r.ForceRebuild3(false); var rbodies=(object[])((PartDoc)r).GetBodies2((int)swBodyType_e.swSolidBody,true); var rmp=(MassProperty)r.Extension.CreateMassProperty();
    Log($"Reopen e={er} rebuild={rb2} bodies={rbodies?.Length} mass={rmp.Mass*1000:F1} g STEP={File.Exists(step)}"); sw.CloseDoc(r.GetTitle());
    return 0; }

  // ---------------- milling variant 8 ----------------
  static int Frez(string outDir,string shotDir){
    shotDir=Path.GetFullPath(shotDir); Directory.CreateDirectory(shotDir); bool ok=true; NewPart();
    PlaneByIndex(1).Select2(false,0); sk.InsertSketch(true); sk.AddToDB=true; Log("Sketch1 on Front");
    // stage 1: full circles R25 (x2), R30, holes Ø30 (x3), straight lines
    sk.CreateCircleByRadius(0,30*MM,0,25*MM); sk.CreateCircleByRadius(0,-30*MM,0,25*MM); sk.CreateCircleByRadius(70*MM,0,0,30*MM);
    sk.CreateCircleByRadius(0,30*MM,0,15*MM); sk.CreateCircleByRadius(0,-30*MM,0,15*MM); sk.CreateCircleByRadius(70*MM,0,0,15*MM);
    sk.CreateLine(-25*MM,30*MM,0,-25*MM,-30*MM,0); sk.CreateLine(25*MM,30*MM,0,70*MM,30*MM,0); sk.CreateLine(25*MM,-30*MM,0,70*MM,-30*MM,0);
    Log("stage 1 segs="+Segs().Count); Shot(Path.Combine(shotDir,"si10f_stage1.bmp"),"*Front");
    { // line ends sit on the circles: make it explicit (point on circle) so Trim sees them as boundaries
      var C1=FindArc(0,30,25); var C2=FindArc(0,-30,25); var C3=FindArc(70,0,30);
      var l1=FindLine(-25,0); var l2=FindLine(47.5,30); var l3=FindLine(47.5,-30);
      Rel("sgCOINCIDENT",Near(l1,-25,30),C1); Rel("sgCOINCIDENT",Near(l1,-25,-30),C2);
      Rel("sgCOINCIDENT",Near(l2,25,30),C1); Rel("sgCOINCIDENT",Near(l2,70,30),C3);
      Rel("sgCOINCIDENT",Near(l3,25,-30),C2); Rel("sgCOINCIDENT",Near(l3,70,-30),C3); }
    // stage 2: Trim Entities (power trim, closest)
    // the straight lines only touch the circles, so Trim (closest) finds no boundary: split each circle at the two
    // line ends (Split Entities) and delete the inner part - the same result as the instructor's Trim
    SplitDel(0,30,25, -25,30, 25,30, 0,5,"R25 top lobe");
    SplitDel(0,-30,25, -25,-30, 25,-30, 0,-5,"R25 bottom lobe");
    SplitDel(70,0,30, 70,30, 70,-30, 40,0,"R30 lobe");
    // stage 3: Sketch Fillet R15 at the two concave corners
    m.ClearSelection2(true);
    bool s1=m.Extension.SelectByID2("","SKETCHPOINT",25*MM,30*MM,0,false,0,null,0); bool s2=m.Extension.SelectByID2("","SKETCHPOINT",25*MM,-30*MM,0,true,0,null,0);
    var fl=sk.CreateFillet(15*MM,(int)swConstrainedCornerAction_e.swConstrainedCornerDeleteGeometry); Log($"  fillet R15: sel={s1}/{s2} ok={(fl!=null)}"); m.ClearSelection2(true);
    Shot(Path.Combine(shotDir,"si10f_stage2.bmp"),"*Front");
    // re-identify entities
    double fx=Math.Sqrt(40*40-15*15);
    var A1=FindArc(0,30,25); var A2=FindArc(0,-30,25); var A3=FindArc(70,0,30); var F1=FindArc(fx,45,15); var F2=FindArc(fx,-45,15);
    var H1=FindArc(0,30,15); var H2=FindArc(0,-30,15); var H3=FindArc(70,0,15);
    var Ll=FindLine(-25,0); var Lt=FindLine(55,30); var Lb=FindLine(55,-30);
    Log("entities found: "+string.Join(",",new object[]{A1,A2,A3,F1,F2,H1,H2,H3,Ll,Lt,Lb}.Select(x=>x==null?"0":"1")));
    // construction centerlines: vertical through the two lobe centres (midpoint at the origin), horizontal to the R30 centre
    var CV=(SketchSegment)sk.CreateCenterLine(0,30*MM,0,0,-30*MM,0); var CH=(SketchSegment)sk.CreateCenterLine(0,0,0,70*MM,0,0);
    Rel("sgVERTICAL2D",CV); Rel("sgHORIZONTAL2D",CH);
    Rel("sgMERGEPOINTS",Near(CV,0,30),Ctr(A1)); Rel("sgMERGEPOINTS",Near(CV,0,-30),Ctr(A2)); Rel("sgATMIDDLE","ORIGIN",CV);
    Rel("sgCOINCIDENT",Near(CH,0,0),"ORIGIN"); Rel("sgMERGEPOINTS",Near(CH,70,0),Ctr(A3));
    // connectivity + tangency
    Join(Ll,A1,-25,30); Join(Ll,A2,-25,-30); Join(Lt,A3,70,30); Join(Lb,A3,70,-30);
    // fillet arcs F1/F2 already carry their coincident + tangent relations from Sketch Fillet
    Rel("sgVERTICAL2D",Ll); Rel("sgHORIZONTAL2D",Lt); Rel("sgHORIZONTAL2D",Lb);
    Rel("sgCONCENTRIC",H1,A1); Rel("sgCONCENTRIC",H2,A2); Rel("sgCONCENTRIC",H3,A3);
    Rel("sgSAMELENGTH",A1,A2); Rel("sgSAMELENGTH",H1,H2,H3); Rel("sgSAMELENGTH",F1,F2);
    Log("relations done, status="+St());
    // Smart Dimensions as on the drawing
    DimV(Ctr(A1),Ctr(A2),60,-45,0); DimH(Ctr(A2),Ctr(A3),70,35,-75);
    DimR(A2,25,-35,-65); DimR(A3,30,110,-30); DimR(H3,30,95,25);
    string st=St(); Log("Sketch1 status = "+st); if(st!="swFullyConstrained") ok=false;
    Shot(Path.Combine(shotDir,"si10f_sketch.bmp"),"*Front");
    sk.AddToDB=false; sk.InsertSketch(true);
    ((Feature)m.FeatureByPositionReverse(0)).Select2(false,0);
    var fe=m.FeatureManager.FeatureExtrusion3(true,false,false,(int)swEndConditions_e.swEndCondBlind,0,0.010,0,false,false,false,false,0,0,false,false,false,false,true,true,true,0,0,false);
    Log("Boss-Extrude1 (Blind 10) "+(fe!=null?fe.Name:"FAILED")); if(fe==null) return 3;
    // expected area: lobes + body
    Finish("Part_SI10_frez_v001",outDir,shotDir,"si10f",0);
    return ok?0:3; }

  // ---------------- turning variant 1 ----------------
  static int Torna(string outDir,string shotDir){
    shotDir=Path.GetFullPath(shotDir); Directory.CreateDirectory(shotDir); bool ok=true; NewPart();
    PlaneByIndex(1).Select2(false,0); sk.InsertSketch(true); sk.AddToDB=true; Log("Sketch1 on Front");
    var CL=(SketchSegment)sk.CreateCenterLine(0,0,0,110*MM,0,0);
    double[,] P={{0,0},{0,16.5},{40,16.5},{40,12.5},{75,12.5},{75,8},{79,8},{79,10},{108,10},{110,8},{110,0}};
    int n=P.GetLength(0); var S=new SketchSegment[n];
    for(int i=0;i<n;i++){ int j=(i+1)%n; S[i]=(SketchSegment)sk.CreateLine(P[i,0]*MM,P[i,1]*MM,0,P[j,0]*MM,P[j,1]*MM,0); }
    SketchPoint Pt(int i)=>(SketchPoint)((SketchLine)S[i]).GetStartPoint2();
    Rel("sgHORIZONTAL2D",CL); Rel("sgCOINCIDENT",(SketchPoint)((SketchLine)CL).GetStartPoint2(),"ORIGIN");
    for(int i=0;i<n;i++){ int j=(i+1)%n; Rel("sgMERGEPOINTS",(SketchPoint)((SketchLine)S[i]).GetEndPoint2(),Pt(j)); }
    for(int i=0;i<n;i++){ int j=(i+1)%n; double dx=P[j,0]-P[i,0], dy=P[j,1]-P[i,1];
      if(Math.Abs(dy)<1e-9) Rel("sgHORIZONTAL2D",S[i]); else if(Math.Abs(dx)<1e-9) Rel("sgVERTICAL2D",S[i]); }
    Rel("sgCOINCIDENT",Pt(0),"ORIGIN"); Rel("sgCOINCIDENT",(SketchPoint)((SketchLine)CL).GetEndPoint2(),Pt(10));
    Log("profile closed + H/V, status="+St());
    DimD(CL,S[1],33,20,-28); DimD(CL,S[3],25,57,-24); DimD(CL,S[5],16,77,-20); DimD(CL,S[7],20,95,-22);
    DimH(Pt(0),Pt(10),110,55,-45); DimH(Pt(3),Pt(10),70,75,28); DimH(Pt(5),Pt(10),35,92,22); DimH(Pt(5),Pt(7),4,77,18);
    DimH(Pt(8),Pt(9),2,109,16); DimV(Pt(8),Pt(9),2,116,9);
    string st=St(); Log("Sketch1 status = "+st); if(st!="swFullyConstrained") ok=false;
    Shot(Path.Combine(shotDir,"si10t_sketch.bmp"),"*Front");
    sk.AddToDB=false; sk.InsertSketch(true);
    ((Feature)m.FeatureByPositionReverse(0)).Select2(false,0);
    var rev=m.FeatureManager.FeatureRevolve2(true,true,false,false,false,false,(int)swEndConditions_e.swEndCondBlind,0,2*Math.PI,0,false,false,0,0,0,0,0,true,true,true);
    Log("Revolve1 "+(rev!=null?rev.Name:"FAILED")); if(rev==null) return 3;
    double v=Math.PI*(16.5*16.5*40+12.5*12.5*35+8*8*4+10*10*29)+Math.PI*2/3*(10*10+10*8+8*8);
    Finish("Part_SI10_torna_v001",outDir,shotDir,"si10t",v);
    return ok?0:3; }
}
