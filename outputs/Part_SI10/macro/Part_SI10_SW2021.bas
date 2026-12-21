' =============================================================================
' Sİ 10 - virtual emal üçün detallar - SOLIDWORKS 2021+ VBA makrosu
'
' 1) Frez emalı, variant 8: 10 mm qalınlığında kontur lövhə, üç Ø30 deşik.
'    Sİ 1-dəki üsul: əvvəlcə R25 (2 ədəd), R30 çevrələri, Ø30 deşiklər və düz
'    xətlər çəkilir; artıq qövslər silinir; iki batıq künc Sketch Fillet R15;
'    əlaqələr + Smart Dimension (tam müəyyən) -> Boss-Extrude1 (Blind 10 mm).
'    Artıq qövslər Split Entities + Delete ilə silinir (nəticəsi Trim ilə eynidir;
'    xətlər çevrələrə yalnız toxunduğu üçün API ilə Trim onları kəsmir).
' 2) Torna emalı, variant 1: 110 mm val. Front Plane-də ox xətti + yarım profil
'    (Ø33 x 40, Ø25, 4 mm Ø16 yiv, Ø20 x 35, 2x45° faska) -> Revolve1 (360°).
'
' İstifadə: Tools > Macro > New... > .swp saxlayın > mətni yapışdırın > F5.
' Hər iki detal makronun yanına yazılır:
'   Part_SI10_frez_v001_SW2021.SLDPRT, Part_SI10_torna_v001_SW2021.SLDPRT
' Addımlar Immediate pəncərəsinə (Ctrl+G) yazılır.
' Status: eyni API ardıcıllığı C# ilə SOLIDWORKS 2027-də sınaqdan keçib
' (frez: 70 057 mm3, torna: 61 818 mm3, hər iki eskiz tam müəyyən);
' VBA modulunun özü bu kompüterdə işlədilməyib.
' =============================================================================
Option Explicit

Private Const MM As Double = 0.001
Private Const PI As Double = 3.14159265358979
Private swApp As SldWorks.SldWorks
Private Part As SldWorks.ModelDoc2
Private sk As SldWorks.SketchManager
Private TS(10) As Object                    ' torna profilinin xətləri

Sub main()
    Dim prevInput As Boolean, msg As String
    On Error GoTo Fail
    Set swApp = Application.SldWorks
    prevInput = swApp.GetUserPreferenceToggle(swUserPreferenceToggle_e.swInputDimValOnCreate)
    swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, False
    msg = BuildFrez()
    msg = msg & vbCrLf & BuildTorna()
    swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, prevInput
    MsgBox msg
    Exit Sub
Fail:
    swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, prevInput
    MsgBox "Xəta: " & Err.Description
End Sub

' ---------------------------------------------------------------- frez (variant 8)
Private Function BuildFrez() As String
    Dim C1 As SldWorks.SketchArc, C2 As SldWorks.SketchArc, C3 As SldWorks.SketchArc
    Dim l1 As SldWorks.SketchLine, l2 As SldWorks.SketchLine, l3 As SldWorks.SketchLine
    Dim A1 As SldWorks.SketchArc, A2 As SldWorks.SketchArc, A3 As SldWorks.SketchArc, F1 As SldWorks.SketchArc, F2 As SldWorks.SketchArc
    Dim H1 As SldWorks.SketchArc, H2 As SldWorks.SketchArc, H3 As SldWorks.SketchArc
    Dim Ll As SldWorks.SketchLine, Lt As SldWorks.SketchLine, Lb As SldWorks.SketchLine
    Dim CV As SldWorks.SketchSegment, CH As SldWorks.SketchSegment, fl As Object, fe As SldWorks.Feature
    Dim fx As Double, st As String

    NewPart
    PlaneByIndex(1).Select2 False, 0
    sk.InsertSketch True
    sk.AddToDB = True
    Debug.Print "Frez: Sketch1 (Front Plane)"

    ' 1-ci mərhələ: tam çevrələr və düz xətlər
    sk.CreateCircleByRadius 0, 30 * MM, 0, 25 * MM
    sk.CreateCircleByRadius 0, -30 * MM, 0, 25 * MM
    sk.CreateCircleByRadius 70 * MM, 0, 0, 30 * MM
    sk.CreateCircleByRadius 0, 30 * MM, 0, 15 * MM
    sk.CreateCircleByRadius 0, -30 * MM, 0, 15 * MM
    sk.CreateCircleByRadius 70 * MM, 0, 0, 15 * MM
    sk.CreateLine -25 * MM, 30 * MM, 0, -25 * MM, -30 * MM, 0
    sk.CreateLine 25 * MM, 30 * MM, 0, 70 * MM, 30 * MM, 0
    sk.CreateLine 25 * MM, -30 * MM, 0, 70 * MM, -30 * MM, 0

    ' xətlərin ucları çevrələrin üzərindədir
    Set C1 = FindArc(0, 30, 25): Set C2 = FindArc(0, -30, 25): Set C3 = FindArc(70, 0, 30)
    Set l1 = FindLine(-25, 0): Set l2 = FindLine(47.5, 30): Set l3 = FindLine(47.5, -30)
    Rel "sgCOINCIDENT", Near(l1, -25, 30), C1
    Rel "sgCOINCIDENT", Near(l1, -25, -30), C2
    Rel "sgCOINCIDENT", Near(l2, 25, 30), C1
    Rel "sgCOINCIDENT", Near(l2, 70, 30), C3
    Rel "sgCOINCIDENT", Near(l3, 25, -30), C2
    Rel "sgCOINCIDENT", Near(l3, 70, -30), C3

    ' 2-ci mərhələ: artıq qövsləri silmək
    SplitDel 0, 30, 25, -25, 30, 25, 30, 0, 5, "R25 yuxarı"
    SplitDel 0, -30, 25, -25, -30, 25, -30, 0, -5, "R25 aşağı"
    SplitDel 70, 0, 30, 70, 30, 70, -30, 40, 0, "R30"

    ' 3-cü mərhələ: Sketch Fillet R15 iki batıq küncdə
    Part.ClearSelection2 True
    Part.Extension.SelectByID2 "", "SKETCHPOINT", 25 * MM, 30 * MM, 0, False, 0, Nothing, 0
    Part.Extension.SelectByID2 "", "SKETCHPOINT", 25 * MM, -30 * MM, 0, True, 0, Nothing, 0
    Set fl = sk.CreateFillet(15 * MM, swConstrainedCornerAction_e.swConstrainedCornerDeleteGeometry)
    If fl Is Nothing Then Err.Raise vbObjectError + 10, "BuildFrez", "Sketch Fillet R15 alınmadı"
    Part.ClearSelection2 True

    fx = Sqr(40 * 40 - 15 * 15)
    Set A1 = FindArc(0, 30, 25): Set A2 = FindArc(0, -30, 25): Set A3 = FindArc(70, 0, 30)
    Set F1 = FindArc(fx, 45, 15): Set F2 = FindArc(fx, -45, 15)
    Set H1 = FindArc(0, 30, 15): Set H2 = FindArc(0, -30, 15): Set H3 = FindArc(70, 0, 15)
    Set Ll = FindLine(-25, 0): Set Lt = FindLine(55, 30): Set Lb = FindLine(55, -30)
    If A1 Is Nothing Or A2 Is Nothing Or A3 Is Nothing Or F1 Is Nothing Or F2 Is Nothing Then _
        Err.Raise vbObjectError + 11, "BuildFrez", "kontur qövsləri tapılmadı"

    ' mərkəz xətləri
    Set CV = sk.CreateCenterLine(0, 30 * MM, 0, 0, -30 * MM, 0)
    Set CH = sk.CreateCenterLine(0, 0, 0, 70 * MM, 0, 0)
    Rel "sgVERTICAL2D", CV
    Rel "sgHORIZONTAL2D", CH
    Rel "sgMERGEPOINTS", Near(CV, 0, 30), A1.GetCenterPoint2
    Rel "sgMERGEPOINTS", Near(CV, 0, -30), A2.GetCenterPoint2
    Rel "sgATMIDDLE", "ORIGIN", CV
    Rel "sgCOINCIDENT", Near(CH, 0, 0), "ORIGIN"
    Rel "sgMERGEPOINTS", Near(CH, 70, 0), A3.GetCenterPoint2

    ' birləşmələr və toxunanlıq
    JoinT Ll, A1, -25, 30
    JoinT Ll, A2, -25, -30
    JoinT Lt, A3, 70, 30
    JoinT Lb, A3, 70, -30
    Rel "sgVERTICAL2D", Ll
    Rel "sgHORIZONTAL2D", Lt
    Rel "sgHORIZONTAL2D", Lb
    Rel "sgCONCENTRIC", H1, A1
    Rel "sgCONCENTRIC", H2, A2
    Rel "sgCONCENTRIC", H3, A3
    Rel "sgSAMELENGTH", A1, A2
    Rel "sgSAMELENGTH", H1, H2, H3
    Rel "sgSAMELENGTH", F1, F2

    ' Smart Dimension (çertyojdakı kimi)
    DimV A1.GetCenterPoint2, A2.GetCenterPoint2, 60, -45, 0
    DimH A2.GetCenterPoint2, A3.GetCenterPoint2, 70, 35, -75
    DimR A2, 25, -35, -65
    DimR A3, 30, 110, -30
    DimR H3, 30, 95, 25                     ' çevrə -> Ø30
    st = SketchStatus()
    Debug.Print "Frez Sketch1: " & st

    sk.AddToDB = False
    sk.InsertSketch True
    Part.FeatureByPositionReverse(0).Select2 False, 0
    Set fe = Part.FeatureManager.FeatureExtrusion3(True, False, False, swEndConditions_e.swEndCondBlind, 0, 10 * MM, 0, _
            False, False, False, False, 0, 0, False, False, False, False, True, True, True, 0, 0, False)
    If fe Is Nothing Then Err.Raise vbObjectError + 12, "BuildFrez", "Boss-Extrude1 yaradılmadı"
    BuildFrez = "Frez (variant 8): " & st & ", " & FinishPart("Part_SI10_frez_v001_SW2021", 70056.6)
End Function

' ---------------------------------------------------------------- torna (variant 1)
Private Function BuildTorna() As String
    Dim CL As SldWorks.SketchSegment, P As Variant, n As Integer, i As Integer, j As Integer
    Dim dx As Double, dy As Double, rv As SldWorks.Feature, st As String, v As Double

    NewPart
    PlaneByIndex(1).Select2 False, 0
    sk.InsertSketch True
    sk.AddToDB = True
    Debug.Print "Torna: Sketch1 (Front Plane)"

    Set CL = sk.CreateCenterLine(0, 0, 0, 110 * MM, 0, 0)
    ' yarım profil (x - ox boyunca, y - radius), saat əqrəbinin əksinə qapalı kontur
    P = Array(0, 0, 0, 16.5, 40, 16.5, 40, 12.5, 75, 12.5, 75, 8, 79, 8, 79, 10, 108, 10, 110, 8, 110, 0)
    n = 11
    For i = 0 To n - 1
        j = (i + 1) Mod n
        Set TS(i) = sk.CreateLine(P(2 * i) * MM, P(2 * i + 1) * MM, 0, P(2 * j) * MM, P(2 * j + 1) * MM, 0)
    Next i

    Rel "sgHORIZONTAL2D", CL
    Rel "sgCOINCIDENT", LStart(CL), "ORIGIN"
    For i = 0 To n - 1
        j = (i + 1) Mod n
        Rel "sgMERGEPOINTS", LEnd(TS(i)), TPt(j)
    Next i
    For i = 0 To n - 1
        j = (i + 1) Mod n
        dx = P(2 * j) - P(2 * i): dy = P(2 * j + 1) - P(2 * i + 1)
        If Abs(dy) < 0.000000001 Then
            Rel "sgHORIZONTAL2D", TS(i)
        ElseIf Abs(dx) < 0.000000001 Then
            Rel "sgVERTICAL2D", TS(i)
        End If
    Next i
    Rel "sgCOINCIDENT", TPt(0), "ORIGIN"
    Rel "sgCOINCIDENT", LEnd(CL), TPt(10)

    ' diametrlər ox xəttinə görə (Ø), uzunluqlar çertyojdakı kimi
    DimD CL, TS(1), 33, 20, -28
    DimD CL, TS(3), 25, 57, -24
    DimD CL, TS(5), 16, 77, -20
    DimD CL, TS(7), 20, 95, -22
    DimH TPt(0), TPt(10), 110, 55, -45
    DimH TPt(3), TPt(10), 70, 75, 28
    DimH TPt(5), TPt(10), 35, 92, 22
    DimH TPt(5), TPt(7), 4, 77, 18
    DimH TPt(8), TPt(9), 2, 109, 16          ' faska 2 x 45°
    DimV TPt(8), TPt(9), 2, 116, 9
    st = SketchStatus()
    Debug.Print "Torna Sketch1: " & st

    sk.AddToDB = False
    sk.InsertSketch True
    Part.FeatureByPositionReverse(0).Select2 False, 0
    Set rv = Part.FeatureManager.FeatureRevolve2(True, True, False, False, False, False, swEndConditions_e.swEndCondBlind, 0, _
            2 * PI, 0, False, False, 0, 0, 0, 0, 0, True, True, True)
    If rv Is Nothing Then Err.Raise vbObjectError + 20, "BuildTorna", "Revolve1 yaradılmadı"
    v = PI * (16.5 ^ 2 * 40 + 12.5 ^ 2 * 35 + 8 ^ 2 * 4 + 10 ^ 2 * 29) + PI * 2 / 3 * (10 ^ 2 + 10 * 8 + 8 ^ 2)
    BuildTorna = "Torna (variant 1): " & st & ", " & FinishPart("Part_SI10_torna_v001_SW2021", v)
End Function

' ---------------------------------------------------------------- ümumi
Private Sub NewPart()
    Dim tpl As String
    tpl = swApp.GetUserPreferenceStringValue(swUserPreferenceStringValue_e.swDefaultTemplatePart)
    If Len(tpl) = 0 Then
        tpl = swApp.GetDocumentTemplate(swDocumentTypes_e.swDocPART, "", 0, 0, 0)
    ElseIf Dir(tpl) = "" Then
        tpl = swApp.GetDocumentTemplate(swDocumentTypes_e.swDocPART, "", 0, 0, 0)
    End If
    Set Part = swApp.NewDocument(tpl, 0, 0, 0)
    If Part Is Nothing Then Err.Raise vbObjectError + 1, "NewPart", "yeni Part yaradılmadı (şablon: " & tpl & ")"
    Part.Extension.SetUserPreferenceInteger swUserPreferenceIntegerValue_e.swUnitSystem, 0, swUnitSystem_e.swUnitSystem_MMGS
    Set sk = Part.SketchManager
End Sub

Private Function FinishPart(nm As String, vExp As Double) As String
    Dim db As String, e As Long, w As Long, outPath As String, mp As Object, nb As Long
    db = Left$(swApp.GetExecutablePath(), InStrRev(swApp.GetExecutablePath(), "\")) & "lang\english\sldmaterials\solidworks materials.sldmat"
    Part.SetMaterialPropertyName2 "", db, "Plain Carbon Steel"
    Part.ForceRebuild3 False
    Part.ActiveView.DisplayMode = swViewDisplayMode_e.swViewDisplayMode_ShadedWithEdges
    Part.ShowNamedView2 "*Isometric", -1
    Part.ViewZoomtofit2
    nb = UBound(Part.GetBodies2(swBodyType_e.swSolidBody, True)) + 1
    Set mp = Part.Extension.CreateMassProperty()
    outPath = swApp.GetCurrentMacroPathFolder() & "\" & nm & ".SLDPRT"
    Part.Extension.SaveAs3 outPath, 0, swSaveAsOptions_e.swSaveAsOptions_Silent, Nothing, Nothing, e, w
    FinishPart = nb & " cisim, həcm " & Format(mp.Volume * 1E+09, "0.0") & " mm3 (gözlənilən " & Format(vExp, "0.0") & "), " & outPath
    Debug.Print FinishPart
End Function

Private Function PlaneByIndex(idx As Integer) As SldWorks.Feature
    Dim f As SldWorks.Feature, k As Integer
    Set f = Part.FirstFeature
    Do While Not f Is Nothing
        If f.GetTypeName2 = "RefPlane" Then
            k = k + 1
            If k = idx Then Set PlaneByIndex = f: Exit Function
        End If
        Set f = f.GetNextFeature
    Loop
End Function

Private Function SketchStatus() As String
    Select Case sk.ActiveSketch.GetConstrainedStatus
        Case swConstrainedStatus_e.swFullyConstrained: SketchStatus = "tam müəyyən"
        Case swConstrainedStatus_e.swUnderConstrained: SketchStatus = "TAM MÜƏYYƏN DEYİL"
        Case swConstrainedStatus_e.swOverConstrained: SketchStatus = "ARTIQ MÜƏYYƏN"
        Case Else: SketchStatus = "status " & sk.ActiveSketch.GetConstrainedStatus
    End Select
End Function

Private Function Segs() As Variant
    Segs = sk.ActiveSketch.GetSketchSegments
End Function

' mərkəzi (cx, cy) və radiusu r olan qövs/çevrə (mm)
Private Function FindArc(ByVal cx As Double, ByVal cy As Double, ByVal r As Double) As SldWorks.SketchArc
    Dim g As Variant, sg As SldWorks.SketchSegment, a As SldWorks.SketchArc, c As SldWorks.SketchPoint, ss As Variant
    ss = Segs()
    If IsEmpty(ss) Then Exit Function
    For Each g In ss
        Set sg = g
        If Not sg.ConstructionGeometry Then
            If sg.GetType = swSketchSegments_e.swSketchARC Then
                Set a = sg: Set c = a.GetCenterPoint2
                If Abs(c.X - cx * MM) < 0.00001 And Abs(c.Y - cy * MM) < 0.00001 And Abs(a.GetRadius - r * MM) < 0.00001 Then
                    Set FindArc = a: Exit Function
                End If
            End If
        End If
    Next g
    Debug.Print "  ! qövs tapılmadı: (" & cx & ", " & cy & ") R" & r
End Function

' orta nöqtəsi (mx, my)-ə ən yaxın düz xətt
Private Function FindLine(ByVal mx As Double, ByVal my As Double) As SldWorks.SketchLine
    Dim g As Variant, sg As SldWorks.SketchSegment, l As SldWorks.SketchLine, p As SldWorks.SketchPoint, q As SldWorks.SketchPoint
    Dim d As Double, bd As Double, ss As Variant
    bd = 1E+30: ss = Segs()
    If IsEmpty(ss) Then Exit Function
    For Each g In ss
        Set sg = g
        If Not sg.ConstructionGeometry Then
            If sg.GetType = swSketchSegments_e.swSketchLINE Then
                Set l = sg: Set p = l.GetStartPoint2: Set q = l.GetEndPoint2
                d = ((p.X + q.X) / 2 - mx * MM) ^ 2 + ((p.Y + q.Y) / 2 - my * MM) ^ 2
                If d < bd Then bd = d: Set FindLine = l
            End If
        End If
    Next g
End Function

' seqmentin (x, y)-ə yaxın ucu
Private Function Near(s As Object, ByVal x As Double, ByVal y As Double) As Object
    Dim a As SldWorks.SketchPoint, b As SldWorks.SketchPoint, sa As SldWorks.SketchArc
    If TypeOf s Is SldWorks.SketchArc Then
        Set sa = s: Set a = sa.GetStartPoint2: Set b = sa.GetEndPoint2
    Else
        Set a = LStart(s): Set b = LEnd(s)
    End If
    If (a.X - x * MM) ^ 2 + (a.Y - y * MM) ^ 2 <= (b.X - x * MM) ^ 2 + (b.Y - y * MM) ^ 2 Then
        Set Near = a
    Else
        Set Near = b
    End If
End Function

Private Function TPt(i As Integer) As Object
    Set TPt = LStart(TS(i))
End Function

' xəttin ucları (SketchSegment -> SketchLine çevrilməsi ilə)
Private Function LStart(o As Object) As Object
    Dim l As SldWorks.SketchLine
    Set l = o: Set LStart = l.GetStartPoint2
End Function

Private Function LEnd(o As Object) As Object
    Dim l As SldWorks.SketchLine
    Set l = o: Set LEnd = l.GetEndPoint2
End Function

' eskiz nöqtəsini və ya seqmentini seçir (tipə uyğun interfeys ilə)
Private Function SelEnt(o As Object) As Boolean
    Dim p As SldWorks.SketchPoint, sg As SldWorks.SketchSegment
    If TypeOf o Is SldWorks.SketchPoint Then
        Set p = o: SelEnt = p.Select4(True, Nothing)
    Else
        Set sg = o: SelEnt = sg.Select4(True, Nothing)
    End If
    If Not SelEnt Then Debug.Print "  ! seçilmədi"
End Function

Private Function PtId(o As Object) As String
    Dim v As Variant, p As SldWorks.SketchPoint
    Set p = o: v = p.GetID
    PtId = v(0) & ":" & v(1)
End Function

Private Sub SelOrigin()
    If Not Part.Extension.SelectByID2("Point1@Origin", "EXTSKETCHPOINT", 0, 0, 0, True, 0, Nothing, 0) Then Debug.Print "  ! Origin seçilmədi"
End Sub

' əlaqə: "ORIGIN" sətri koordinat başlanğıcını seçir
Private Sub Rel(ByVal c As String, ParamArray e() As Variant)
    Dim i As Integer
    Part.ClearSelection2 True
    For i = LBound(e) To UBound(e)
        If VarType(e(i)) = vbString Then
            SelOrigin
        Else
            SelEnt e(i)
        End If
    Next i
    Part.SketchAddConstraints c
    Part.ClearSelection2 True
    If sk.ActiveSketch.GetConstrainedStatus = swConstrainedStatus_e.swOverConstrained Then Debug.Print "  ! artıq müəyyən: " & c
End Sub

' iki seqmenti ucdan birləşdirir və toxunan edir
Private Sub JoinT(s1 As Object, s2 As Object, ByVal x As Double, ByVal y As Double)
    Dim p As Object, q As Object
    Set p = Near(s1, x, y): Set q = Near(s2, x, y)
    If PtId(p) <> PtId(q) Then Rel "sgMERGEPOINTS", p, q
    Rel "sgTANGENT", s1, s2
End Sub

' çevrəni (x1,y1) və (x2,y2) nöqtələrindən bölür, (px,py) nöqtəsini saxlayan qövsü silir
Private Sub SplitDel(ByVal cx As Double, ByVal cy As Double, ByVal r As Double, ByVal x1 As Double, ByVal y1 As Double, _
                     ByVal x2 As Double, ByVal y2 As Double, ByVal px As Double, ByVal py As Double, what As String)
    Dim g As Variant, sg As SldWorks.SketchSegment, a As SldWorks.SketchArc, circ As SldWorks.SketchArc, inner As SldWorks.SketchArc
    Dim c As SldWorks.SketchPoint, s0 As SldWorks.SketchPoint, e0 As SldWorks.SketchPoint, ss As Variant
    Dim ang As Double, aS As Double, aE As Double, span As Double, off As Double
    ss = Segs()
    For Each g In ss
        Set sg = g
        If Not sg.ConstructionGeometry Then
            If sg.GetType = swSketchSegments_e.swSketchARC Then
                Set a = sg
                If a.IsCircle <> 0 Then
                    Set c = a.GetCenterPoint2
                    If Abs(c.X - cx * MM) < 0.000001 And Abs(c.Y - cy * MM) < 0.000001 And Abs(a.GetRadius - r * MM) < 0.000001 Then Set circ = a
                End If
            End If
        End If
    Next g
    If circ Is Nothing Then Err.Raise vbObjectError + 30, "SplitDel", "çevrə tapılmadı: " & what
    Part.ClearSelection2 True
    SelEnt circ
    sk.SplitClosedSegment x1 * MM, y1 * MM, 0, x2 * MM, y2 * MM, 0
    Part.ClearSelection2 True

    ang = Atn2(py - cy, px - cx)
    ss = Segs()
    For Each g In ss
        Set sg = g
        If Not sg.ConstructionGeometry Then
            If sg.GetType = swSketchSegments_e.swSketchARC Then
                Set a = sg
                If a.IsCircle = 0 Then
                    Set c = a.GetCenterPoint2
                    If Abs(c.X - cx * MM) < 0.000001 And Abs(c.Y - cy * MM) < 0.000001 And Abs(a.GetRadius - r * MM) < 0.000001 Then
                        Set s0 = a.GetStartPoint2: Set e0 = a.GetEndPoint2
                        aS = Atn2(s0.Y / MM - cy, s0.X / MM - cx): aE = Atn2(e0.Y / MM - cy, e0.X / MM - cx)
                        If a.GetRotationDir = 1 Then
                            span = NormA(aE - aS): off = NormA(ang - aS)
                        Else
                            span = NormA(aS - aE): off = NormA(aS - ang)
                        End If
                        If off < span Then Set inner = a
                    End If
                End If
            End If
        End If
    Next g
    If inner Is Nothing Then Err.Raise vbObjectError + 31, "SplitDel", "silinəcək qövs tapılmadı: " & what
    SelEnt inner
    Part.Extension.DeleteSelection2 0
    Part.ClearSelection2 True
    Debug.Print "  bölündü və silindi: " & what
End Sub

Private Sub SetDim(dd As Object, ByVal v As Double, tag As String)
    If dd Is Nothing Then Debug.Print "  ! ölçü yaradılmadı: " & tag: Exit Sub
    dd.GetDimension2(0).SetSystemValue3 v * MM, swSetValueInConfiguration_e.swSetValue_InThisConfiguration, Empty
    Part.ClearSelection2 True
End Sub

Private Sub DimR(s As Object, ByVal v As Double, ByVal tx As Double, ByVal ty As Double)
    Part.ClearSelection2 True
    SelEnt s
    SetDim Part.AddDimension2(tx * MM, ty * MM, 0), v, "R/Ø" & v
End Sub

Private Sub DimH(a As Object, b As Object, ByVal v As Double, ByVal tx As Double, ByVal ty As Double)
    Part.ClearSelection2 True
    SelEnt a: SelEnt b
    SetDim Part.AddHorizontalDimension2(tx * MM, ty * MM, 0), v, "H" & v
End Sub

Private Sub DimV(a As Object, b As Object, ByVal v As Double, ByVal tx As Double, ByVal ty As Double)
    Part.ClearSelection2 True
    SelEnt a: SelEnt b
    SetDim Part.AddVerticalDimension2(tx * MM, ty * MM, 0), v, "V" & v
End Sub

' ox xəttinə görə diametr ölçüsü (Ø)
Private Sub DimD(axis As Object, ln As Object, ByVal dia As Double, ByVal tx As Double, ByVal ty As Double)
    Dim er As Long, dd As Object
    Part.ClearSelection2 True
    SelEnt axis: SelEnt ln
    Set dd = Part.Extension.AddSpecificDimension(tx * MM, ty * MM, 0, swDimensionType_e.swDiametricLinearDimension, er)
    SetDim dd, dia, "Ø" & dia
End Sub

Private Function Atn2(ByVal y As Double, ByVal x As Double) As Double
    If x > 0 Then
        Atn2 = Atn(y / x)
    ElseIf x < 0 Then
        If y >= 0 Then Atn2 = Atn(y / x) + PI Else Atn2 = Atn(y / x) - PI
    Else
        If y >= 0 Then Atn2 = PI / 2 Else Atn2 = -PI / 2
    End If
End Function

Private Function NormA(ByVal t As Double) As Double
    Do While t < 0: t = t + 2 * PI: Loop
    Do While t >= 2 * PI: t = t - 2 * PI: Loop
    NormA = t
End Function
