// Sİ 6 variant 2 — spur gear m=4, z=20 drawn like the instructor (involute replaced by an arc), then the 2-gear assembly + animation.
// usage: si6.exe part <outDir> <shotDir>
//        si6.exe asm  <gearSldprt> <asmDir> <shotDir>
using System; using System.IO; using System.Linq; using System.Collections.Generic;
using SolidWorks.Interop.sldworks; using SolidWorks.Interop.swconst; using SolidWorks.Interop.swmotionstudy;

class B {
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
  struct RECT{ public int L,T,R,B; }
  static SldWorks sw; static ModelDoc2 m; static SketchManager sk; static MathUtility mu;
  const double MM=0.001;
  static void Log(string s){ Console.WriteLine(DateTime.Now.ToString("HH:mm:ss ")+s); Console.Out.Flush(); }
  static bool Bmp(ModelDoc2 d,string f){ var v=(ModelView)d.ActiveView; RECT r; GetClientRect(new IntPtr(v.GetViewHWndx64()),out r); return d.SaveBMP(f,r.R-r.L,r.B-r.T); }
  static void Sel(object e){ bool ok = e is SketchPoint p ? p.Select4(true,null) : ((SketchSegment)e).Select4(true,null); if(!ok) Log("  !select failed"); }
  static void SelOrigin(){ if(!m.Extension.SelectByID2("Point1@Origin","EXTSKETCHPOINT",0,0,0,true,0,null,0)) Log("  !origin select failed"); }
  static string St()=> ((swConstrainedStatus_e)((Sketch)sk.ActiveSketch).GetConstrainedStatus()).ToString();
  static void Rel(string c, params object[] e){ m.ClearSelection2(true); foreach(var x in e){ if(x is string s && s=="ORIGIN") SelOrigin(); else Sel(x);} m.SketchAddConstraints(c); m.ClearSelection2(true); if(St()=="swOverConstrained") Log("  OVER after "+c); }
  static void Dim(DisplayDimension d,double v,string tag){ if(d==null){ Log("  !dimension null "+tag); return; } ((Dimension)d.GetDimension2(0)).SetSystemValue3(v,(int)swSetValueInConfiguration_e.swSetValue_InThisConfiguration,null); m.ClearSelection2(true); if(St()=="swOverConstrained") Log("  OVER after dim "+tag); }
  static SketchPoint SP(SketchSegment s,bool start){ if(s is SketchLine l) return (SketchPoint)(start?l.GetStartPoint2():l.GetEndPoint2()); var a=(SketchArc)s; return (SketchPoint)(start?a.GetStartPoint2():a.GetEndPoint2()); }
  static Feature PlaneByIndex(int idx){ int n=0; var f=(Feature)m.FirstFeature(); while(f!=null){ if(f.GetTypeName2()=="RefPlane"){ n++; if(n==idx) return f; } f=(Feature)f.GetNextFeature(); } return null; }
  // sketch (u,v) [mm] -> model [m]
  static double[] SkToModel(double u,double v){ var xf=((MathTransform)((Sketch)sk.ActiveSketch).ModelToSketchTransform).Inverse() as MathTransform;
    var p=(MathPoint)mu.CreatePoint(new double[]{u*MM,v*MM,0}); p=(MathPoint)p.MultiplyTransform(xf); return (double[])p.ArrayData; }
  static List<SketchSegment> Segs(){ var o=(object[])((Sketch)sk.ActiveSketch).GetSketchSegments(); return o==null?new List<SketchSegment>():o.Cast<SketchSegment>().ToList(); }
  static void Trim(double u,double v,string what,SketchSegment seg=null){ int n0=Segs().Count; var p=SkToModel(u,v); m.ClearSelection2(true);
    bool sel= seg!=null ? seg.Select4(false,null) : m.Extension.SelectByID2("","SKETCHSEGMENT",p[0],p[1],p[2],false,0,null,0); if(!sel) Log("  !trim select failed "+what);
    sk.SketchTrim((int)swSketchTrimChoice_e.swSketchTrimClosest,u*MM,v*MM,0); int n1=Segs().Count; if(n1==n0) Log($"  trim {what}: segs {n0}->{n1}"); m.ClearSelection2(true); }
  static void ZoomSk(double u1,double v1,double u2,double v2){ var a=SkToModel(u1,v1); var b=SkToModel(u2,v2); m.ViewZoomTo2(a[0],a[1],a[2],b[0],b[1],b[2]); m.GraphicsRedraw2(); }
  static void Shot3D(string file,string view){ m.ShowNamedView2(view,-1); m.ViewZoomtofit2(); m.GraphicsRedraw2(); Log("  shot "+Path.GetFileName(file)+" "+Bmp(m,file)); }
  static void Dump(string tag){ Log("  --- "+tag); foreach(var g in Segs()){ string ty=((swSketchSegments_e)g.GetType()).ToString(); var a0=SP2(g,true); var b0=SP2(g,false);
      string extra = g is SketchArc ar ? $" R={ar.GetRadius()/MM:F3} circle={ar.IsCircle()}" : ""; Log($"     {ty}{(g.ConstructionGeometry?"(c)":"")} ({a0.X/MM:F2},{a0.Y/MM:F2})->({b0.X/MM:F2},{b0.Y/MM:F2}){extra}"); } }
  static SketchPoint SP2(SketchSegment s,bool start){ if(s is SketchLine l) return (SketchPoint)(start?l.GetStartPoint2():l.GetEndPoint2()); if(s is SketchArc a) return (SketchPoint)(start?a.GetStartPoint2():a.GetEndPoint2()); return null; }
  static DisplayDimension AD(double u,double v){ var p=SkToModel(u,v); return (DisplayDimension)m.AddDimension2(p[0],p[1],p[2]); }
  static DisplayDimension ADV(double u,double v){ var p=SkToModel(u,v); return (DisplayDimension)m.AddVerticalDimension2(p[0],p[1],p[2]); }
  static double Deg(double r)=>r*180/Math.PI;

  static int bgApp=-1,bgCol=-1; static bool inputDim=false, shade=true; static double anim=-1;
  static void Start(){
    if(System.Diagnostics.Process.GetProcessesByName("SLDWORKS").Length>0) throw new Exception("SOLIDWORKS is already running - close it first (the builder must not attach to the user's session)");
    sw=(SldWorks)Activator.CreateInstance(Type.GetTypeFromProgID("SldWorks.Application"));
    sw.Visible=true; sw.FrameState=(int)swWindowState_e.swWindowMaximized; sw.UserControl=false; mu=(MathUtility)sw.GetMathUtility();
    Log("Start SW rev "+sw.RevisionNumber());
    inputDim=sw.GetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate); sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate,false);
    bgApp=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance);
    bgCol=sw.GetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground);
    sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,(int)swColorsBackgroundAppearance_e.swColorsBackgroundAppearance_Plain);
    sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,0xFFFFFF);
    shade=sw.GetUserPreferenceToggle((int)swUserPreferenceToggle_e.swShadedSketchContours); sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swShadedSketchContours,false);
    anim=sw.GetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed); sw.SetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed,0);
  }
  static void Stop(){ if(sw==null) return; try{
      sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swInputDimValOnCreate,inputDim);
      sw.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swShadedSketchContours,shade);
      if(bgApp>=0){ sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swColorsBackgroundAppearance,bgApp); sw.SetUserPreferenceIntegerValue((int)swUserPreferenceIntegerValue_e.swSystemColorsViewportBackground,bgCol); }
      if(anim>=0) sw.SetUserPreferenceDoubleValue((int)swUserPreferenceDoubleValue_e.swViewAnimationSpeed,anim);
      sw.CloseAllDocuments(true); sw.ExitApp(); }catch{} }

  [STAThread] static int Main(string[] a){
    try{ Start(); return a[0]=="part" ? Part(a[1],a[2]) : a[0]=="avi" ? Avi(a[1],a[2]) : a[0]=="frames" ? Frames(a[1],a[2]) : Asm(a[1],a[2],a[3]); }
    catch(Exception ex){ Log("ERR "+ex); return 1; }
    finally{ Stop(); }
  }

  // ======================= PART =======================
  static int Part(string outDir,string shotDir){
    Directory.CreateDirectory(outDir); Directory.CreateDirectory(shotDir); bool ok=true;
    string name="Part_SI6_v001", sldprt=Path.Combine(outDir,name+".SLDPRT"), step=Path.Combine(outDir,name+".STEP");
    string tpl=sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplatePart);
    if(string.IsNullOrEmpty(tpl)||!File.Exists(tpl)) tpl=sw.GetDocumentTemplate((int)swDocumentTypes_e.swDocPART,"",0,0,0);
    m=(ModelDoc2)sw.NewDocument(tpl,0,0,0);
    m.Extension.SetUserPreferenceInteger((int)swUserPreferenceIntegerValue_e.swUnitSystem,0,(int)swUnitSystem_e.swUnitSystem_MMGS);
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swShadedSketchContours,0,false);
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewSketchRelations,0,false);
    sk=m.SketchManager;

    // gear data (instructor): m=4, z=20, d=80, da=88, df=70, alpha=20 deg, AB=pi*m/2=6.28, Sc=2.748 (tooth thickness on da), rf=0.8, Dv=16, b=20
    const double R=40, Ra=44, Rf=35, A20=20*Math.PI/180; const int Z=20;
    double hs=2.748/2; var P1=(x:hs, y:Math.Sqrt(Ra*Ra-hs*hs));
    double th=(Math.PI*4/2)/2/R; var P2=(x:R*Math.Sin(th), y:R*Math.Cos(th));
    var Mid=(x:(P1.x+P2.x)/2, y:(P1.y+P2.y)/2); double dx=P1.x-P2.x, dy=P1.y-P2.y; double nx=dy, ny=-dx;
    double det=Math.Cos(A20)*(-ny)-(-nx)*Math.Sin(A20); double t=(Mid.x*(-ny)-(-nx)*(Mid.y-40))/det;
    var C=(x:t*Math.Cos(A20), y:40+t*Math.Sin(A20)); double rho=Math.Sqrt((C.x-P1.x)*(C.x-P1.x)+(C.y-P1.y)*(C.y-P1.y));
    // flank / root-circle intersection (right flank)
    double dd=Math.Sqrt(C.x*C.x+C.y*C.y), aa=(Rf*Rf-rho*rho+dd*dd)/(2*dd), hh=Math.Sqrt(Rf*Rf-aa*aa);
    double ux=C.x/dd, uy=C.y/dd; var q1=(x:ux*aa-uy*hh, y:uy*aa+ux*hh); var q2=(x:ux*aa+uy*hh, y:uy*aa-ux*hh); var RR=q1.x>q2.x?q1:q2;
    (double x,double y) FlankAt(double r){ double a2=(r*r-rho*rho+dd*dd)/(2*dd), h2=Math.Sqrt(r*r-a2*a2); var w1=(x:ux*a2-uy*h2,y:uy*a2+ux*h2); var w2=(x:ux*a2+uy*h2,y:uy*a2-ux*h2);
      return (Math.Abs(w1.x-P2.x)+Math.Abs(w1.y-P2.y) < Math.Abs(w2.x-P2.x)+Math.Abs(w2.y-P2.y)) ? w1 : w2; }
    var Lo=FlankAt(33.5); var Hi=FlankAt(45.5);
    Log($"tooth: P1=({P1.x:F4},{P1.y:F4}) P2=({P2.x:F4},{P2.y:F4}) C=({C.x:F4},{C.y:F4}) rho={rho:F4} root=({RR.x:F4},{RR.y:F4}) at {Deg(Math.Atan2(RR.x,RR.y)):F3} deg");

    PlaneByIndex(2).Select2(false,0); sk.InsertSketch(true); Log("Sketch1 on Top");
    sk.AddToDB=true;
    // 1-2) three concentric circles: da, d (construction), df is drawn later (step 14)
    var cA=(SketchSegment)sk.CreateCircleByRadius(0,0,0,Ra*MM);
    var cP=(SketchSegment)sk.CreateCircleByRadius(0,0,0,R*MM); cP.ConstructionGeometry=true;
    // 3) symmetry axis
    var cl=(SketchSegment)sk.CreateCenterLine(0,36*MM,0,0,47*MM,0);
    // pitch point on the axis
    var pp=sk.CreatePoint(0,R*MM,0);
    // 6) 20 deg line through the pitch point
    var l20=(SketchSegment)sk.CreateLine(-17*MM,(40-17*Math.Tan(A20))*MM,0,8*MM,(40+8*Math.Tan(A20))*MM,0); l20.ConstructionGeometry=true;
    // 7) Sc = 2.748 (tooth thickness on da), 8) AB = 6.28 (tooth thickness on d)
    var sc=(SketchSegment)sk.CreateLine(-P1.x*MM,P1.y*MM,0,P1.x*MM,P1.y*MM,0); sc.ConstructionGeometry=true;
    var ab=(SketchSegment)sk.CreateLine(-P2.x*MM,P2.y*MM,0,P2.x*MM,P2.y*MM,0); ab.ConstructionGeometry=true;
    // 8) join points 1 and 2, 9) perpendicular from its middle -> meets the 20 deg line = arc centre
    var p12=(SketchSegment)sk.CreateLine(P1.x*MM,P1.y*MM,0,P2.x*MM,P2.y*MM,0); p12.ConstructionGeometry=true;
    var bis=(SketchSegment)sk.CreateLine(Mid.x*MM,Mid.y*MM,0,C.x*MM,C.y*MM,0); bis.ConstructionGeometry=true;
    // 10-11) profile arc from the centre through points 1 and 2, down to df
    var fr=(SketchSegment)sk.CreateArc(C.x*MM,C.y*MM,0,Lo.x*MM,Lo.y*MM,0,Hi.x*MM,Hi.y*MM,0,1);
    Log("construction drawn, status="+St());
    // relations
    Rel("sgVERTICAL2D",cl); Rel("sgVERTICALPOINTS2D",SP(cl,true),"ORIGIN");
    Rel("sgCOINCIDENT",(SketchPoint)((SketchArc)cA).GetCenterPoint2(),"ORIGIN"); Rel("sgCOINCIDENT",(SketchPoint)((SketchArc)cP).GetCenterPoint2(),"ORIGIN");
    Rel("sgCOINCIDENT",pp,cl); Rel("sgCOINCIDENT",pp,cP); Rel("sgCOINCIDENT",pp,l20);
    Rel("sgHORIZONTAL2D",sc); Rel("sgCOINCIDENT",SP(sc,false),cA); Rel("sgSYMMETRIC",SP(sc,true),SP(sc,false),cl);
    Rel("sgHORIZONTAL2D",ab); Rel("sgCOINCIDENT",SP(ab,false),cP); Rel("sgSYMMETRIC",SP(ab,true),SP(ab,false),cl);
    Rel("sgMERGEPOINTS",SP(p12,true),SP(sc,false)); Rel("sgMERGEPOINTS",SP(p12,false),SP(ab,false));
    Rel("sgATMIDDLE",SP(bis,true),p12); Rel("sgPERPENDICULAR",bis,p12); Rel("sgCOINCIDENT",SP(bis,false),l20);
    Rel("sgMERGEPOINTS",(SketchPoint)((SketchArc)fr).GetCenterPoint2(),SP(bis,false)); Rel("sgCOINCIDENT",SP(sc,false),fr);
    // dimensions
    m.ClearSelection2(true); Sel(cA); Dim((DisplayDimension)AD(30,52),2*Ra*MM,"da");
    m.ClearSelection2(true); Sel(cP); Dim((DisplayDimension)AD(-33,47),2*R*MM,"d");
    m.ClearSelection2(true); Sel(sc); Dim((DisplayDimension)AD(0,47.5),2.748*MM,"Sc");
    m.ClearSelection2(true); Sel(ab); Dim((DisplayDimension)AD(0,37.3),2*P2.x*MM,"AB");
    m.ClearSelection2(true); Sel(l20); Sel(sc); Dim((DisplayDimension)AD(11,44.5),A20,"20deg");
    Log("tooth construction status="+St());
    // 12) mirror the profile about the axis
    m.ClearSelection2(true); Sel(fr); Sel(cl); m.SketchMirror(); m.ClearSelection2(true);
    var fl=Segs().FirstOrDefault(s=>s.GetType()==(int)swSketchSegments_e.swSketchARC && !s.ConstructionGeometry && Math.Abs(((SketchPoint)((SketchArc)s).GetCenterPoint2()).X/MM+C.x)<1e-3);
    Log("mirror -> left flank "+(fl!=null)+", status="+St());
    // 11) trim da: keep the tooth tip
    Trim(0,-Ra,"da (keep tip)");
    var up=FlankAt(45.2); Trim(up.x,up.y,"right flank above da",fr); Trim(-up.x,up.y,"left flank above da",fl);
    var tip=Segs().FirstOrDefault(s=>s.GetType()==(int)swSketchSegments_e.swSketchARC && !s.ConstructionGeometry && Math.Abs(((SketchArc)s).GetRadius()/MM-Ra)<1e-3);
    Log("tip arc "+(tip!=null)+", status="+St());
    foreach(var g in Segs()){ if(g.GetType()==(int)swSketchSegments_e.swSketchARC){ var ar=(SketchArc)g; var c0=(SketchPoint)ar.GetCenterPoint2(); var s0=(SketchPoint)ar.GetStartPoint2(); var e0=(SketchPoint)ar.GetEndPoint2();
        Log($"   arc{(g.ConstructionGeometry?"(c)":"")} R={ar.GetRadius()/MM:F3} c=({c0.X/MM:F2},{c0.Y/MM:F2}) s=({s0.X/MM:F2},{s0.Y/MM:F2}) e=({e0.X/MM:F2},{e0.Y/MM:F2}) circle={ar.IsCircle()}"); } }
    { var pm=SkToModel(0,-Ra); Log($"   sketch(0,-44) -> model ({pm[0]/MM:F2},{pm[1]/MM:F2},{pm[2]/MM:F2})"); }
    m.ShowNamedView2("*Top",-1);
    m.ClearSelection2(true); foreach(var g in new object[]{fr,fl,tip,l20,sc,ab,bis,cl}) if(g!=null) Sel(g); m.ViewZoomToSelection(); m.ViewZoomout(); m.ClearSelection2(true); m.GraphicsRedraw2();
    Log("  shot si6_stage1 "+Bmp(m,Path.Combine(shotDir,"si6_stage1.bmp")));
    if(System.Environment.GetEnvironmentVariable("STOP1")=="1") return 9;

    // 13) circular sketch pattern of the profile (flank, flank, tip) x20 about the origin
    m.ClearSelection2(true); Sel(fr); Sel(fl); Sel(tip);
    double refR=(Lo.y+Ra)/2, refA=1.5*Math.PI;   // pattern reference = centre of the selection box (0, refR)
    int before=Segs().Count;
    bool pat=sk.CreateCircularSketchStepAndRepeat(refR*MM,refA,Z,2*Math.PI/Z,true,"",false,false,false);
    m.ClearSelection2(true);
    int flanks=Segs().Count(s=>s.GetType()==(int)swSketchSegments_e.swSketchARC && !s.ConstructionGeometry && Math.Abs(((SketchArc)s).GetRadius()/MM-rho)<1e-3);
    // check one copy sits where a 18 deg rotation of the right flank centre should be
    double ang=2*Math.PI/Z; var cRot=(x:C.x*Math.Cos(ang)-C.y*Math.Sin(ang), y:C.x*Math.Sin(ang)+C.y*Math.Cos(ang));
    bool rotOk=Segs().Any(s=>s.GetType()==(int)swSketchSegments_e.swSketchARC && Math.Abs(((SketchPoint)((SketchArc)s).GetCenterPoint2()).X/MM-cRot.x)<1e-3 && Math.Abs(((SketchPoint)((SketchArc)s).GetCenterPoint2()).Y/MM-cRot.y)<1e-3);
    Log($"circular pattern {pat}: segs {before}->{Segs().Count}, flank arcs={flanks}, rotated copy at origin={rotOk}, status={St()}");
    { var cs=Segs().Where(g=>g is SketchArc ar && !g.ConstructionGeometry && Math.Abs(ar.GetRadius()/MM-rho)<1e-3).Select(g=>(SketchPoint)((SketchArc)g).GetCenterPoint2()).Select(q=>(x:q.X/MM,y:q.Y/MM)).ToList();
      // circumcentre of three right-flank centres (every second entry may be left/right) -> use all, least squares via 3 picks
      var A0=cs[0]; var B0=cs.FirstOrDefault(q=>Math.Abs(q.x-A0.x)>1&&Math.Abs(Math.Sqrt(q.x*q.x+q.y*q.y)-Math.Sqrt(A0.x*A0.x+A0.y*A0.y))<50); 
      foreach(var q in cs.Take(8)) Log($"   centre ({q.x:F3},{q.y:F3})");
      var tri=cs.Where(q=>Math.Abs(Math.Sqrt((q.x-C.x)*(q.x-C.x)+(q.y-C.y)*(q.y-C.y)))>1e-3).Take(2).ToList(); }
    if(flanks!=2*Z || !rotOk) throw new Exception("sketch pattern did not produce 20 teeth about the origin");

    // 14) df circle, trim under every tooth, root fillets rf=0.8
    var cF=(SketchSegment)sk.CreateCircleByRadius(0,0,0,Rf*MM);
    Rel("sgCOINCIDENT",(SketchPoint)((SketchArc)cF).GetCenterPoint2(),"ORIGIN");
    m.ClearSelection2(true); Sel(cF); Dim((DisplayDimension)AD(-26,-40),2*Rf*MM,"df");
    for(int k=0;k<Z;k++){ double f=Math.PI/2+k*ang; Trim(Rf*Math.Cos(f),Rf*Math.Sin(f),"df under tooth "+k); }
    var dn=FlankAt(34.2);
    for(int k=0;k<Z;k++){ double f=k*ang; foreach(var sg in new[]{1.0,-1.0}){
        double cx0=sg*C.x*Math.Cos(f)-C.y*Math.Sin(f), cy0=sg*C.x*Math.Sin(f)+C.y*Math.Cos(f);
        var arc=Segs().FirstOrDefault(g=>g is SketchArc ar && !g.ConstructionGeometry && Math.Abs(ar.GetRadius()/MM-rho)<1e-3 && Math.Abs(((SketchPoint)ar.GetCenterPoint2()).X/MM-cx0)<1e-3 && Math.Abs(((SketchPoint)ar.GetCenterPoint2()).Y/MM-cy0)<1e-3);
        double sx=sg*dn.x; Trim(sx*Math.Cos(f)-dn.y*Math.Sin(f), sx*Math.Sin(f)+dn.y*Math.Cos(f),"stub below df "+k,arc); } }
    int roots=Segs().Count(s=>s.GetType()==(int)swSketchSegments_e.swSketchARC && !s.ConstructionGeometry && Math.Abs(((SketchArc)s).GetRadius()/MM-Rf)<1e-3);
    Log("root arcs="+roots+" status="+St());
    // corner points = flank ends on df
    var pts=((object[])((Sketch)sk.ActiveSketch).GetSketchPoints2()).Cast<SketchPoint>().ToList();
    var corners=new List<SketchPoint>();
    for(int k=0;k<Z;k++){ double f=k*ang; foreach(var sx in new[]{RR.x,-RR.x}){ double X=sx*Math.Cos(f)-RR.y*Math.Sin(f), Y=sx*Math.Sin(f)+RR.y*Math.Cos(f);
        var hit=pts.FirstOrDefault(p=>Math.Abs(p.X/MM-X)<1e-3&&Math.Abs(p.Y/MM-Y)<1e-3); if(hit!=null&&!corners.Contains(hit)) corners.Add(hit); } }
    m.ClearSelection2(true); foreach(var p in corners) p.Select4(true,null);
    var fil=sk.CreateFillet(0.8*MM,(int)swConstrainedCornerAction_e.swConstrainedCornerDeleteGeometry); m.ClearSelection2(true);
    int fillets=Segs().Count(s=>s.GetType()==(int)swSketchSegments_e.swSketchARC && Math.Abs(((SketchArc)s).GetRadius()/MM-0.8)<1e-4);
    Log($"corners={corners.Count} fillets={fillets} status={St()}");

    // 15) Dv=16 bore + keyway (b=5, t=10.3 from the centre), trim the circle inside the keyway
    var cB=(SketchSegment)sk.CreateCircleByRadius(0,0,0,8*MM);
    double yk=Math.Sqrt(64-2.5*2.5);
    var k1=(SketchSegment)sk.CreateLine(2.5*MM,yk*MM,0,2.5*MM,10.3*MM,0);
    var k2=(SketchSegment)sk.CreateLine(2.5*MM,10.3*MM,0,-2.5*MM,10.3*MM,0);
    var k3=(SketchSegment)sk.CreateLine(-2.5*MM,10.3*MM,0,-2.5*MM,yk*MM,0);
    Rel("sgMERGEPOINTS",SP(k1,false),SP(k2,true)); Rel("sgMERGEPOINTS",SP(k2,false),SP(k3,true));
    Trim(0,8,"bore under keyway");
    var bore=Segs().FirstOrDefault(s=>s.GetType()==(int)swSketchSegments_e.swSketchARC && Math.Abs(((SketchArc)s).GetRadius()/MM-8)<1e-4);
    if(bore!=null){ Rel("sgCOINCIDENT",(SketchPoint)((SketchArc)bore).GetCenterPoint2(),"ORIGIN");
      m.ClearSelection2(true); Sel(bore); var dv=AD(-10,-11); Dim(dv,8*MM,"Dv (radius 8)"); if(dv!=null){ dv.Diametric=true; Log("  Dv shown diametric="+dv.Diametric+" value="+((Dimension)dv.GetDimension2(0)).SystemValue/MM); } }
    Rel("sgVERTICAL2D",k1); Rel("sgVERTICAL2D",k3); Rel("sgHORIZONTAL2D",k2); Rel("sgSYMMETRIC",SP(k2,true),SP(k2,false),cl);
    m.ClearSelection2(true); Sel(k2); Dim((DisplayDimension)AD(0,13),5*MM,"b");
    m.ClearSelection2(true); Sel(k2); SelOrigin(); Dim((DisplayDimension)ADV(7,5),10.3*MM,"t");
    string st=St(); Log("Sketch1 final status="+st);
    m.ViewZoomtofit2(); Log("  shot si6_sketch "+Bmp(m,Path.Combine(shotDir,"si6_sketch.bmp")));
    m.ClearSelection2(true); foreach(var g in Segs().Where(g=>{ if(g.ConstructionGeometry) return false; var o=(object[])null; var sp=SP(g,true); return Math.Abs(sp.X/MM)<12 && sp.Y/MM>25; })) g.Select4(true,null); m.ViewZoomToSelection(); m.ClearSelection2(true); m.GraphicsRedraw2();
    Log("  shot si6_sketch_zoom "+Bmp(m,Path.Combine(shotDir,"si6_sketch_zoom.bmp")));
    sk.InsertSketch(true);

    // 16) Extrude Boss 20 mm
    ((Feature)m.FeatureByPositionReverse(0)).Select2(false,0);
    var fe=m.FeatureManager.FeatureExtrusion3(true,false,false,(int)swEndConditions_e.swEndCondBlind,0,0.020,0,false,false,false,false,0,0,false,false,false,false,true,true,true,0,0,false);
    Log("Boss-Extrude1 "+(fe!=null?fe.Name:"FAILED")); if(fe==null) ok=false;
    string cfg=((Configuration)m.GetActiveConfiguration()).Name;
    ((PartDoc)m).SetMaterialPropertyName2(cfg,@"C:\Program Files\SOLIDWORKS Corp\SOLIDWORKS\lang\english\sldmaterials\solidworks materials.sldmat","Plain Carbon Steel");
    m.ForceRebuild3(false);
    { string db; string mat=((PartDoc)m).GetMaterialPropertyName2(cfg,out db); Log("material: '"+mat+"' cfg="+cfg); }
    var bodies=(object[])((PartDoc)m).GetBodies2((int)swBodyType_e.swSolidBody,true);
    var box=(double[])((PartDoc)m).GetPartBox(true); var mp=(MassProperty)m.Extension.CreateMassProperty();
    Log($"bodies={bodies?.Length} box=({(box[3]-box[0])*1000:F3} x {(box[4]-box[1])*1000:F3} x {(box[5]-box[2])*1000:F3}) vol={mp.Volume*1e6:F4} cm3 mass={mp.Mass*1000:F2} g");
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,true);
    ((ModelView)m.ActiveView).DisplayMode=(int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges;
    Shot3D(Path.Combine(shotDir,"si6_1.bmp"),"*Isometric"); Shot3D(Path.Combine(shotDir,"si6_2.bmp"),"*Trimetric");
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,false);
    m.ShowNamedView2("*Isometric",-1); m.ViewZoomtofit2();
    int er=0,wr=0;
    Log("SaveAs SLDPRT "+m.Extension.SaveAs3(sldprt,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent,null,null,ref er,ref wr)+$" e={er} w={wr}");
    Log("SaveAs STEP "+m.Extension.SaveAs3(step,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent|(int)swSaveAsOptions_e.swSaveAsOptions_Copy,null,null,ref er,ref wr)+$" e={er} w={wr}");
    sw.CloseDoc(m.GetTitle());
    var r=(ModelDoc2)sw.OpenDoc6(sldprt,(int)swDocumentTypes_e.swDocPART,(int)swOpenDocOptions_e.swOpenDocOptions_Silent,"",ref er,ref wr);
    bool rb=r.ForceRebuild3(false); var rbodies=(object[])((PartDoc)r).GetBodies2((int)swBodyType_e.swSolidBody,true);
    var rmp=(MassProperty)r.Extension.CreateMassProperty(); Log($"Reopen e={er} rebuild={rb} bodies={rbodies?.Length} mass={rmp.Mass*1000:F1} g vol={rmp.Volume*1e6:F3} cm3 STEP={File.Exists(step)}");
    sw.CloseDoc(r.GetTitle());
    return ok?0:3;
  }

  // re-shoot the animation frames from the saved assembly with ONE fixed zoom (no per-frame zoom-to-fit)
  static int Frames(string asmPath,string dir){
    asmPath=Path.GetFullPath(asmPath); dir=Path.GetFullPath(dir); Directory.CreateDirectory(dir); int er=0,wr=0;
    m=(ModelDoc2)sw.OpenDoc6(asmPath,(int)swDocumentTypes_e.swDocASSEMBLY,(int)swOpenDocOptions_e.swOpenDocOptions_Silent,"",ref er,ref wr); Log("asm open "+(m!=null)+" e="+er);
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,true);
    ((ModelView)m.ActiveView).DisplayMode=(int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges;
    var mgr=(MotionStudyManager)m.Extension.GetMotionStudyManager(); var st=mgr.GetMotionStudy("Motion Study 1");
    Log("activate "+st.Activate()+" calculate "+st.Calculate());
    st.SetTime(0); m.ShowNamedView2("*Top",-1); m.ViewZoomtofit2(); m.ViewZoomout(); m.GraphicsRedraw2();
    var v=(ModelView)m.ActiveView; double sc0=v.Scale2; var o0=(double[])((MathTransform)v.Orientation3).ArrayData;
    var tr0=(MathVector)v.Translation3; var orient0=(MathTransform)v.Orientation3;
    for(int i=0;i<60;i++){ st.SetTime(i*5.0/60); double scB=v.Scale2;
      v.Orientation3=orient0; v.Scale2=sc0; v.Translation3=tr0; m.GraphicsRedraw2();
      if(i%5==0||Math.Abs(scB-sc0)>1e-6) Log($"   f{i:D3} scale before={scB:F5} after={v.Scale2:F5}");
      Bmp(m,Path.Combine(dir,$"f{i:D3}.bmp")); }
    var o1=(double[])((MathTransform)v.Orientation3).ArrayData; Log($"frames saved, view scale {sc0:F5} -> {v.Scale2:F5}, translation ({o0[9]:F4},{o0[10]:F4}) -> ({o1[9]:F4},{o1[10]:F4})");
    return 0;
  }

  static int Avi(string asmPath,string avi){
    asmPath=Path.GetFullPath(asmPath); avi=Path.GetFullPath(avi); int er=0,wr=0;
    m=(ModelDoc2)sw.OpenDoc6(asmPath,(int)swDocumentTypes_e.swDocASSEMBLY,(int)swOpenDocOptions_e.swOpenDocOptions_Silent,"",ref er,ref wr); Log("asm open "+(m!=null)+" e="+er);
    var mgr=(MotionStudyManager)m.Extension.GetMotionStudyManager(); var st=mgr.GetMotionStudy("Motion Study 1");
    Log("activate "+st.Activate()+" type="+st.StudyType+" features="+st.GetMotionFeaturesCount()); Log("calculate "+st.Calculate()+" dur="+st.GetDuration());
    st.SetTime(0); m.ViewZoomtofit2();
    int k=0;
    foreach(var (isz,w,h,fps) in new[]{((int)swSaveAVIImageSize_e.swImage_Screen,0,0,10.0),((int)swSaveAVIImageSize_e.swImage_Custom,800,600,10.0),((int)swSaveAVIImageSize_e.swImage_640x480,640,480,7.5)}){
      k++; string f=Path.Combine(Path.GetDirectoryName(avi),$"try{k}.avi");
      var ap=(AVIParameter)mgr.CreateAVIParameter();
      Log($"  default params: size={ap.ImageSize} {ap.ScreenWidth}x{ap.ScreenHeight} fps={ap.FramePerSecond} entire={ap.SaveEntireAnimation} t={ap.StartTime}-{ap.EndTime} renderer={ap.RendererType} out={ap.OutputType}");
      ap.ImageSize=isz; if(w>0){ ap.ScreenWidth=w; ap.ScreenHeight=h; } ap.FramePerSecond=fps; ap.SaveEntireAnimation=true; ap.StartTime=0; ap.EndTime=st.GetDuration();
      Log($"  try{k} saving ..."); bool ok=st.SaveToAVI(f,ap); Log($"  try{k} -> {ok} exists={File.Exists(f)} size={(File.Exists(f)?new FileInfo(f).Length:0)}");
      if(File.Exists(f) && new FileInfo(f).Length>0){ if(File.Exists(avi)) File.Delete(avi); File.Move(f,avi); Log("AVI saved "+avi); return 0; }
    }
    return 4;
  }

  // ======================= ASSEMBLY =======================
  static SelectData SD(int mark){ var d=(SelectData)((SelectionMgr)m.SelectionManager).CreateSelectData(); d.Mark=mark; return d; }
  static Face2 BoreFace(Component2 c){ object info; var bs=(object[])c.GetBodies3((int)swBodyType_e.swSolidBody,out info);
    foreach(Body2 b in bs) foreach(Face2 f in (object[])b.GetFaces()){ var su=(Surface)f.GetSurface(); if(su.IsCylinder()){ var cp=(double[])su.CylinderParams; if(Math.Abs(cp[6]-0.008)<1e-6) return f; } } return null; }
  static double RotY(Component2 c){ var t=(MathTransform)c.Transform2; var d=(double[])t.ArrayData; return Deg(Math.Atan2(d[2],d[0])); }
  static void Place(Component2 c,double x,double y,double z,double degY){ double a=degY*Math.PI/180, ca=Math.Cos(a), sa=Math.Sin(a);
    var arr=new double[]{ca,0,-sa, 0,1,0, sa,0,ca, x,y,z, 1, 0,0,0}; c.Transform2=(MathTransform)mu.CreateTransform(arr); }
  static double InterfVol(AssemblyDoc ad){ var idm=ad.InterferenceDetectionManager; idm.TreatCoincidenceAsInterference=false; var r=(object[])idm.GetInterferences(); double v=0; if(r!=null) foreach(IInterference i in r) v+=i.Volume; idm.Done(); return v*1e9; }
  static int Interf(AssemblyDoc ad){ try{ var idm=ad.InterferenceDetectionManager; idm.TreatCoincidenceAsInterference=false; idm.IncludeMultibodyPartInterferences=false;
      var r=(object[])idm.GetInterferences(); int n=r==null?0:r.Length; double v=0; if(r!=null) foreach(IInterference i in r) v+=i.Volume; idm.Done(); Log($"  interference count={n} vol={v*1e9:F3} mm3"); return n; }catch(Exception e){ Log("  interference check failed "+e.Message); return -1; } }

  static int Asm(string gear,string asmDir,string shotDir){
    gear=Path.GetFullPath(gear); asmDir=Path.GetFullPath(asmDir); shotDir=Path.GetFullPath(shotDir);
    Directory.CreateDirectory(asmDir); Directory.CreateDirectory(shotDir); bool ok=true; int er=0,wr=0;
    string asmPath=Path.Combine(asmDir,"Asm_SI6_v001.SLDASM"), avi=Path.Combine(asmDir,"Asm_SI6_v001.avi");
    // open the gear first so AddComponent5 finds it
    var gd=(ModelDoc2)sw.OpenDoc6(gear,(int)swDocumentTypes_e.swDocPART,(int)swOpenDocOptions_e.swOpenDocOptions_Silent,"",ref er,ref wr); Log("gear opened "+(gd!=null)+" e="+er);
    string tpl=sw.GetUserPreferenceStringValue((int)swUserPreferenceStringValue_e.swDefaultTemplateAssembly);
    if(string.IsNullOrEmpty(tpl)||!File.Exists(tpl)) tpl=sw.GetDocumentTemplate((int)swDocumentTypes_e.swDocASSEMBLY,"",0,0,0);
    m=(ModelDoc2)sw.NewDocument(tpl,0,0,0); var ad=(AssemblyDoc)m; sk=m.SketchManager;
    m.Extension.SetUserPreferenceInteger((int)swUserPreferenceIntegerValue_e.swUnitSystem,0,(int)swUnitSystem_e.swUnitSystem_MMGS);
    string asmTitle=Path.GetFileNameWithoutExtension(m.GetTitle()); Log("assembly "+asmTitle);
    // 1) 3D sketch: two parallel lines, 80 mm apart, 20 mm long, not touching the origin
    sk.Insert3DSketch(true); sk.AddToDB=true;
    var L1=(SketchSegment)sk.CreateLine(-0.040,0,0,-0.040,0.020,0); var L2=(SketchSegment)sk.CreateLine(0.040,0,0,0.040,0.020,0);
    Rel("sgALONGY",L1); Rel("sgALONGY",L2);
    m.ClearSelection2(true); Sel(L1); Dim((DisplayDimension)m.AddDimension2(-0.050,0.010,0),0.020,"L1");
    m.ClearSelection2(true); Sel(L2); Dim((DisplayDimension)m.AddDimension2(0.050,0.010,0),0.020,"L2");
    m.ClearSelection2(true); Sel(L1); Sel(L2); Dim((DisplayDimension)m.AddDimension2(0,0.030,0),0.080,"a=80");
    Log("3D sketch status="+St());
    var s1=SP(L1,true); var s2=SP(L2,true);
    Log($"  L1 start=({s1.X/MM:F2},{s1.Y/MM:F2},{s1.Z/MM:F2}) L2 start=({s2.X/MM:F2},{s2.Y/MM:F2},{s2.Z/MM:F2})");
    m.ShowNamedView2("*Isometric",-1); m.ViewZoomtofit2(); m.GraphicsRedraw2(); Log("  shot si6_asm_sketch "+Bmp(m,Path.Combine(shotDir,"si6_asm_sketch.bmp")));
    sk.AddToDB=false; sk.Insert3DSketch(true);
    Log("still editing sketch: "+(sk.ActiveSketch!=null));
    { var f=(Feature)m.FirstFeature(); while(f!=null){ if(f.GetTypeName2()=="3DProfileFeature") Log("layout sketch "+f.Name); f=(Feature)f.GetNextFeature(); } }
    // 2) insert the gear twice, float both, turn gear 2 by 9 deg (half a pitch) so a tooth faces a gap
    var c1=ad.AddComponent5(gear,0,"",false,"",-0.040,0.050,0.060); var c2=ad.AddComponent5(gear,0,"",false,"",0.040,0.050,0.060);
    Log("components "+(c1!=null)+" "+(c2!=null)+" "+c1?.Name2+" "+c2?.Name2);
    m.ClearSelection2(true); c1.Select4(false,null,false); c2.Select4(true,null,false); ad.UnfixComponent(); m.ClearSelection2(true);
    Place(c1,-0.040,0.050,0.060,0); Place(c2,0.040,0.050,0.060,9); m.GraphicsRedraw2();
    Log($"  float c1={c1.IsFixed()} c2={c2.IsFixed()}  rotY c1={RotY(c1):F2} c2={RotY(c2):F2}");
    // 3) mates: gear origin <-> line start (Coincident), bore <-> line (Concentric)
    Mate2 Mt(int type,int align,bool flip,string tag,double r1=0,double r2=0){ int e=0; var mt=ad.AddMate5(type,align,flip,0,0,0,r1,r2,0,0,0,false,false,0,out e); Log($"  mate {tag}: {(mt!=null)} err={e}"); if(mt==null) ok=false; m.ClearSelection2(true); return mt; }
    foreach(var (c,sp,L,tag) in new[]{(c1,s1,L1,"1"),(c2,s2,L2,"2")}){
      m.ClearSelection2(true);
      bool a1=m.Extension.SelectByID2("Point1@Origin@"+c.Name2+"@"+asmTitle,"EXTSKETCHPOINT",0,0,0,false,1,null,0); bool a2=sp.Select4(true,SD(1)); Log($"  sel origin{tag}={a1} lineStart={a2}");
      Mt((int)swMateType_e.swMateCOINCIDENT,(int)swMateAlign_e.swMateAlignALIGNED,false,"coincident "+tag);
      var bf=BoreFace(c); bool b1=((Entity)bf).Select4(false,SD(1)); bool b2=L.Select4(true,SD(1)); Log($"  sel bore{tag}={b1} line={b2}");
      Mt((int)swMateType_e.swMateCONCENTRIC,(int)swMateAlign_e.swMateAlignALIGNED,false,"concentric "+tag);
    }
    m.EditRebuild3();
    Log($"  after mates rotY c1={RotY(c1):F2} c2={RotY(c2):F2}");
    foreach(var c in new[]{c1,c2}){ var d=(double[])((MathTransform)c.Transform2).ArrayData; Log($"   {c.Name2} R=[{d[0]:F3} {d[1]:F3} {d[2]:F3} | {d[3]:F3} {d[4]:F3} {d[5]:F3} | {d[6]:F3} {d[7]:F3} {d[8]:F3}] t=({d[9]/MM:F2},{d[10]/MM:F2},{d[11]/MM:F2})"); }
    // phase gear 2 so a tooth of gear 1 enters a gap of gear 2 (the instructor's 9 deg turn): try candidate turns, keep the one without interference
    void TurnC2(double deg){ double a=deg*Math.PI/180, ca=Math.Cos(a), sa=Math.Sin(a);
      var ry=(MathTransform)mu.CreateTransform(new double[]{ca,0,-sa, 0,1,0, sa,0,ca, 0,0,0, 1, 0,0,0});
      c2.Transform2=(MathTransform)ry.Multiply((MathTransform)c2.Transform2); m.EditRebuild3(); }
    double sum=RotY(c1)+RotY(c2); double need=((9-sum)%18+18)%18; Log($"  phase sum={sum:F2} -> need {need:F2}");
    double best=double.MaxValue, bestTurn=0, done=0;
    foreach(var cand in new[]{-need, need, 18-need, need-18, 9-need, need-9}){
      TurnC2(cand-done); done=cand; double v=InterfVol(ad); Log($"   turn {cand:F2}: rotY c2={RotY(c2):F2} interference={v:F3} mm3"); if(v<best-1e-6){ best=v; bestTurn=cand; } if(v<1e-3) break; }
    if(Math.Abs(done-bestTurn)>1e-9) TurnC2(bestTurn-done);
    Log($"  gear 2 turned {bestTurn:F2} deg, interference {best:F3} mm3, rotY c1={RotY(c1):F2} c2={RotY(c2):F2}");
    // 4) Gear mate (ratio from the bores 16:16 = 1:1)
    bool flip=System.Environment.GetEnvironmentVariable("GEARFLIP")=="1";
    { var f1=BoreFace(c1); var f2=BoreFace(c2); m.ClearSelection2(true); ((Entity)f1).Select4(false,SD(1)); ((Entity)f2).Select4(true,SD(1));
      Mt((int)swMateType_e.swMateGEAR,(int)swMateAlign_e.swMateAlignALIGNED,flip,"gear (flip="+flip+")",0.080,0.080); }
    m.EditRebuild3(); Interf(ad);
    m.Extension.SetUserPreferenceToggle((int)swUserPreferenceToggle_e.swViewDisplayHideAllTypes,0,true);
    ((ModelView)m.ActiveView).DisplayMode=(int)swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges;
    Shot3D(Path.Combine(shotDir,"si6_asm_1.bmp"),"*Isometric"); Shot3D(Path.Combine(shotDir,"si6_asm_top.bmp"),"*Top");
    Log("SaveAs SLDASM "+m.Extension.SaveAs3(asmPath,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent,null,null,ref er,ref wr)+$" e={er} w={wr}");
    // 5) Motion study (Animation): rotary motor on gear 1
    m.ShowNamedView2("*Top",-1); m.ViewZoomtofit2();
    var mgr=(MotionStudyManager)m.Extension.GetMotionStudyManager();
    var names=(object[])mgr.GetMotionStudyNames(); Log("motion studies: "+(names==null?"none":string.Join(",",names)));
    var st=names!=null&&names.Length>0 ? mgr.GetMotionStudy((string)names[0]) : mgr.CreateMotionStudy();
    st.StudyType=(int)swMotionStudyType_e.swMotionStudyTypeAssembly; bool act=st.Activate(); Log("study activate="+act);
    var md=(SimulationMotorFeatureData)st.CreateDefinition((int)swFeatureNameID_e.swFmAEMRotationalMotor);
    var bf1=BoreFace(c1); md.Location=bf1; md.DirectionReference=bf1;
    md.MotionType=(int)swSimulationMotorMotionType_e.swSimulationMotorMotion_Constant; md.ConstantSpeedMotor(12);
    var mf=st.CreateFeature(md); Log("motor created="+(mf!=null));
    st.SetDuration(5); bool calc=st.Calculate(); Log("calculate="+calc+" duration="+st.GetDuration());
    st.SetTime(1.0); m.GraphicsRedraw2(); Log($"  t=1s rotY c1={RotY(c1):F2} c2={RotY(c2):F2}"); Interf(ad);
    st.SetTime(0); m.GraphicsRedraw2();
    Log("SaveAs SLDASM (with study) "+m.Extension.SaveAs3(asmPath,0,(int)swSaveAsOptions_e.swSaveAsOptions_Silent,null,null,ref er,ref wr)+$" e={er} w={wr}");
    // 6) frames for the GIF (one turn of gear 1 = 5 s, 60 frames, Top + Isometric)
    string fr=Path.Combine(shotDir,"frames"); Directory.CreateDirectory(fr);
    for(int i=0;i<60;i++){ st.SetTime(i*5.0/60); m.ViewZoomtofit2(); m.GraphicsRedraw2(); Bmp(m,Path.Combine(fr,$"f{i:D3}.bmp")); }
    Log("frames saved"); st.SetTime(0);
    if(System.Environment.GetEnvironmentVariable("NOAVI")!="1"){
      var ap=(AVIParameter)mgr.CreateAVIParameter(); ap.SaveEntireAnimation=true; ap.FramePerSecond=12; ap.ImageSize=(int)swSaveAVIImageSize_e.swImage_800x600;
      Log("saving AVI ..."); bool av=st.SaveToAVI(avi,ap); Log("AVI "+av+" exists="+File.Exists(avi)+" size="+(File.Exists(avi)?new FileInfo(avi).Length:0)); }
    sw.CloseDoc(m.GetTitle());
    var r=(ModelDoc2)sw.OpenDoc6(asmPath,(int)swDocumentTypes_e.swDocASSEMBLY,(int)swOpenDocOptions_e.swOpenDocOptions_Silent,"",ref er,ref wr);
    bool rb=r.ForceRebuild3(false); var comps=(object[])((AssemblyDoc)r).GetComponents(true); Log($"Reopen asm e={er} w={wr} rebuild={rb} components={comps?.Length}");
    return ok?0:3;
  }
}
