' =============================================================================
' Sİ 8, variant 8 (şəkil b): profillərdən qaynaq karkası - SOLIDWORKS 2021+ VBA makrosu
' a = 550, b = 550, c = 1000, d = 1000 mm, ISO rectangular tube 120 x 80 x 8
'
' Müəllimin ardıcıllığı:
'   3DSketch1 (üst düzbucaqlı, 4 bərabər ayaq, "a" məsafəsində ikinci düzbucaqlı,
'   iki yan üzdə dayaqlar; tam müəyyən) -> Weldment -> Structural Member1..5
'   (hər müstəvi/istiqamət üçün bir qrup) -> Trim/Extend1..4 (dayaqların ucları
'   üst boruya və ayaqlara qədər kəsilir) -> End cap1 (ayaqların altı, 5 mm)
'
' İstifadə (laboratoriyada, SOLIDWORKS 2021):
'   Tools > Macro > New... > istənilən ad ilə .swp saxlayın > açılan redaktorda
'   bütün mətni silib bu faylın mətnini yapışdırın > F5 (Run).
'   Model makronun saxlandığı qovluğa Part_SI8_v002_SW2021.SLDPRT kimi yazılır.
'
' Status: eyni API ardıcıllığı C# ilə SOLIDWORKS 2027-də sınaqdan keçib
' (3DSketch1 tam müəyyən, 5 Structural Member, 4 Trim/Extend, End cap1, 20 cisim, 265.5 kq).
' VBA modulunun özü bu kompüterdə işlədilməyib - Immediate (Ctrl+G) pəncərəsinə baxın.
' =============================================================================
Option Explicit

Private Const MM As Double = 0.001
Private Const A_ As Double = 550     ' üst çərçivədən ikinci çərçivəyə qədər
Private Const B_ As Double = 550     ' en (dərinlik)
Private Const C_ As Double = 1000    ' uzunluq
Private Const D_ As Double = 1000    ' ayaqların hündürlüyü
Private Const SIZE_ As String = "120 x 80 x 8"

Private swApp As SldWorks.SldWorks
Private Part As SldWorks.ModelDoc2
Private sk As SldWorks.SketchManager

Sub main()
    Dim fm As SldWorks.FeatureManager
    Dim yr As Integer, tpl As String, prof As String, profDir As String
    Dim e As Long, w As Long, prevInput As Boolean
    Dim k As Integer, i As Integer, ns As Integer
    Dim f As SldWorks.Feature, skName As String
    On Error GoTo Fail

    Set swApp = Application.SldWorks
    yr = CInt(Split(swApp.RevisionNumber(), ".")(0)) + 1992
    Debug.Print "SOLIDWORKS " & yr

    tpl = swApp.GetUserPreferenceStringValue(swUserPreferenceStringValue_e.swDefaultTemplatePart)
    If Len(tpl) = 0 Or Dir(tpl) = "" Then tpl = swApp.GetDocumentTemplate(swDocumentTypes_e.swDocPART, "", 0, 0, 0)
    Set Part = swApp.NewDocument(tpl, 0, 0, 0)
    Set sk = Part.SketchManager: Set fm = Part.FeatureManager
    Part.Extension.SetUserPreferenceInteger swUserPreferenceIntegerValue_e.swUnitSystem, 0, swUnitSystem_e.swUnitSystem_MMGS
    prevInput = swApp.GetUserPreferenceToggle(swUserPreferenceToggle_e.swInputDimValOnCreate)
    swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, False

    ' ---------- 3D eskiz: X - c boyu, Z - b boyu, Y - yuxarı; üst düzbucaqlının küncü koordinat başlanğıcında ----------
    sk.Insert3DSketch True
    sk.AddToDB = True
    Dim tAB As Object, tBC As Object, tCD As Object, tDA As Object
    Set tAB = L(0, 0, 0, C_, 0, 0): Set tBC = L(C_, 0, 0, C_, 0, B_)
    Set tCD = L(C_, 0, B_, 0, 0, B_): Set tDA = L(0, 0, B_, 0, 0, 0)
    Rel "sgMERGEPOINTS", P1(tAB), P0(tBC): Rel "sgMERGEPOINTS", P1(tBC), P0(tCD)
    Rel "sgMERGEPOINTS", P1(tCD), P0(tDA): Rel "sgMERGEPOINTS", P1(tDA), P0(tAB)
    Rel "sgCOINCIDENT", P0(tAB), "ORIGIN"
    Rel "sgALONGX3D", tAB: Rel "sgALONGX3D", tCD: Rel "sgALONGZ3D", tBC: Rel "sgALONGZ3D", tDA
    Part.ClearSelection2 True: tAB.Select4 True, Nothing: SetDim Part.AddDimension2(C_ / 2 * MM, 60 * MM, -60 * MM), C_
    Part.ClearSelection2 True: tDA.Select4 True, Nothing: SetDim Part.AddDimension2(-60 * MM, 60 * MM, B_ / 2 * MM), B_

    ' dörd şaquli ayaq, Equal + bir ölçü (d)
    Dim legs(3) As Object, cx As Variant, cz As Variant, top(3) As Object
    cx = Array(0, C_, C_, 0): cz = Array(0, 0, B_, B_)
    Set top(0) = P0(tAB): Set top(1) = P0(tBC): Set top(2) = P0(tCD): Set top(3) = P0(tDA)
    For i = 0 To 3
        Set legs(i) = L(cx(i), 0, cz(i), cx(i), -D_, cz(i))
        Rel "sgMERGEPOINTS", P0(legs(i)), top(i)
        Rel "sgALONGY3D", legs(i)
    Next i
    Part.ClearSelection2 True
    For i = 0 To 3: legs(i).Select4 True, Nothing: Next i
    Part.SketchAddConstraints "sgSAMELENGTH"
    Part.ClearSelection2 True: legs(3).Select4 True, Nothing: SetDim Part.AddDimension2(-80 * MM, -D_ / 2 * MM, (B_ + 40) * MM), D_

    ' ikinci düzbucaqlı "a" məsafəsində, küncləri ayaqlar üzərində
    Dim mAB As Object, mBC As Object, mCD As Object, mDA As Object, mc(3) As Object
    Set mAB = L(0, -A_, 0, C_, -A_, 0): Set mBC = L(C_, -A_, 0, C_, -A_, B_)
    Set mCD = L(C_, -A_, B_, 0, -A_, B_): Set mDA = L(0, -A_, B_, 0, -A_, 0)
    Rel "sgMERGEPOINTS", P1(mAB), P0(mBC): Rel "sgMERGEPOINTS", P1(mBC), P0(mCD)
    Rel "sgMERGEPOINTS", P1(mCD), P0(mDA): Rel "sgMERGEPOINTS", P1(mDA), P0(mAB)
    Set mc(0) = P0(mAB): Set mc(1) = P0(mBC): Set mc(2) = P0(mCD): Set mc(3) = P0(mDA)
    For i = 0 To 3: Rel "sgCOINCIDENT", mc(i), legs(i): Next i
    Rel "sgPARALLEL", mAB, tAB: Rel "sgPARALLEL", mBC, tBC: Rel "sgPARALLEL", mCD, tCD
    Part.ClearSelection2 True: top(3).Select4 True, Nothing: mc(3).Select4 True, Nothing
    SetDim Part.AddDimension2(-60 * MM, -A_ / 2 * MM, (B_ + 60) * MM), A_

    ' dayaqlar: b üzündə (x = 0) və c üzündə (z = 0), aşağı künclərdən üst tilin ortasına
    Dim br1 As Object, br2 As Object, br3 As Object, br4 As Object
    Set br1 = L(0, -A_, 0, 0, 0, B_ / 2): Set br2 = L(0, 0, B_ / 2, 0, -A_, B_)
    Set br3 = L(0, -A_, 0, C_ / 2, 0, 0): Set br4 = L(C_ / 2, 0, 0, C_, -A_, 0)
    Rel "sgMERGEPOINTS", P0(br1), mc(0): Rel "sgMERGEPOINTS", P1(br2), mc(3)
    Rel "sgMERGEPOINTS", P1(br1), P0(br2): Rel "sgATMIDDLE", P1(br1), tDA
    Rel "sgMERGEPOINTS", P0(br3), mc(0): Rel "sgMERGEPOINTS", P1(br4), mc(1)
    Rel "sgMERGEPOINTS", P1(br3), P0(br4): Rel "sgATMIDDLE", P1(br3), tAB
    Debug.Print "3D eskiz: " & StatusName(sk.ActiveSketch.GetConstrainedStatus())
    sk.AddToDB = False
    sk.Insert3DSketch True
    skName = Part.FeatureByPositionReverse(0).Name

    ' ---------- Weldment + Structural Member (hər qrup ayrıca) ----------
    fm.InsertWeldmentFeature
    profDir = "C:\ProgramData\SolidWorks\SOLIDWORKS " & yr & "\weldment profiles\iso\rectangular tube"
    If Dir(profDir & "\" & SIZE_ & ".sldlfp") <> "" Then
        prof = profDir & "\" & SIZE_ & ".sldlfp"               ' köhnə quruluş: hər ölçü ayrıca fayl
    Else
        prof = profDir & ".sldlfp"                              ' yeni quruluş: bir fayl, ölçülər konfiqurasiya kimi
    End If
    Debug.Print "profil: " & prof
    ' profil faylı seçilmiş ölçüdə yüklənməlidir, əks halda InsertStructuralWeldment Nothing qaytarır
    swApp.OpenDoc6 prof, swDocumentTypes_e.swDocPART, swOpenDocOptions_e.swOpenDocOptions_Silent Or swOpenDocOptions_e.swOpenDocOptions_ReadOnly, SIZE_, e, w
    swApp.ActivateDoc3 Part.GetTitle(), False, 0, e

    Dim groups(4) As Variant, memb(4) As SldWorks.Feature
    groups(0) = Array(tAB, tBC, tCD, tDA)
    groups(1) = Array(mAB, mBC, mCD, mDA)
    groups(2) = Array(legs(0), legs(1), legs(2), legs(3))
    groups(3) = Array(br1, br2)
    groups(4) = Array(br3, br4)
    For k = 0 To 4
        Part.ClearSelection2 True: ns = 0
        For i = 0 To UBound(groups(k))
            If Part.Extension.SelectByID2(groups(k)(i).GetName() & "@" & skName, "EXTSKETCHSEGMENT", 0, 0, 0, True, 0, Nothing, 0) Then ns = ns + 1
        Next i
        Set f = fm.InsertStructuralWeldment(prof, swConnectedSegmentsOption_e.swConnectedSegments_SimpleCut, 0)
        If f Is Nothing Then Err.Raise vbObjectError + 2001, "main", "Structural Member" & (k + 1) & " yaradılmadı (" & ns & " xətt seçilmişdi)"
        f.Name = "Structural Member" & (k + 1)
        Debug.Print f.Name & ": " & ns & " xətt"
        If k = 4 Then
            ' c üzündəki dayaqların profili 90° döndərilir ki, 80 mm-lik tərəfi üst boru kimi üzə perpendikulyar olsun
            Dim smd As SldWorks.StructuralMemberFeatureData
            Set smd = f.GetDefinition(): smd.AccessSelections Part, Nothing
            smd.RotationAngle = 3.14159265358979 / 2
            f.ModifyDefinition smd, Part, Nothing
        End If
        Set memb(k) = f
    Next k

    ' ---------- Trim/Extend (End trim): dayaqların yuxarı ucu üst boruya, aşağı ucu ayaqlara qədər ----------
    TrimTo memb(3), memb(0), Array(0, 0, B_ / 2), Empty, 1
    TrimTo memb(4), memb(0), Array(C_ / 2, 0, 0), Empty, 2
    TrimTo memb(3), memb(2), Array(0, -A_, 0), Array(0, -A_, B_), 3
    TrimTo memb(4), memb(2), Array(0, -A_, 0), Array(C_, -A_, 0), 4

    ' ---------- End Cap: ayaqların aşağı ucları (y = -d) ----------
    Dim bodies As Variant, faces As Variant, b As Variant, fc As Variant, nf As Integer
    Dim su As SldWorks.Surface, pp As Variant, bx As Variant
    Part.ClearSelection2 True
    bodies = Part.GetBodies2(swBodyType_e.swSolidBody, True)
    For Each b In bodies
        faces = b.GetFaces()
        For Each fc In faces
            Set su = fc.GetSurface()
            If su.IsPlane() Then
                pp = su.PlaneParams: bx = fc.GetBox()
                If Abs(pp(1)) > 0.99 And Abs(bx(1) + D_ * MM) < 0.00001 And Abs(bx(4) + D_ * MM) < 0.00001 Then
                    fc.Select4 True, Nothing: nf = nf + 1
                End If
            End If
        Next fc
    Next b
    Set f = fm.InsertEndCapFeature3(0.005, False, False, 0, 0, 0, False, 0, False, swEndCapThicknessDirection_e.swSpecifyInset)
    If f Is Nothing Then Debug.Print "End Cap yaradılmadı (" & nf & " üz seçilmişdi) - əl ilə əlavə edin" Else Debug.Print "End cap1: " & nf & " üz"

    ' ---------- material, rebuild, saxlama ----------
    Dim db As String
    db = Left$(swApp.GetExecutablePath(), InStrRev(swApp.GetExecutablePath(), "\")) & "lang\english\sldmaterials\solidworks materials.sldmat"
    Part.SetMaterialPropertyName2 "", db, "Plain Carbon Steel"
    Part.ForceRebuild3 False
    Part.ShowNamedView2 "*Isometric", -1: Part.ViewZoomtofit2
    Dim outPath As String
    outPath = swApp.GetCurrentMacroPathFolder() & "\Part_SI8_v002_SW2021.SLDPRT"
    Part.Extension.SaveAs3 outPath, 0, swSaveAsOptions_e.swSaveAsOptions_Silent, Nothing, Nothing, e, w
    Debug.Print "saxlanıldı: " & outPath & " (e=" & e & ")"
    swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, prevInput
    MsgBox "Karkas hazırdır: " & outPath
    Exit Sub
Fail:
    swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, prevInput
    MsgBox "Xəta: " & Err.Description
End Sub

' Bodies of a structural member feature
Private Function BodiesOf(f As SldWorks.Feature) As Collection
    Dim c As New Collection, fc As Variant, b As SldWorks.Body2, x As Variant, found As Boolean
    For Each fc In f.GetFaces()
        Set b = fc.GetBody(): found = False
        For Each x In c
            If x.Name = b.Name Then found = True
        Next x
        If Not found Then c.Add b
    Next fc
    Set BodiesOf = c
End Function

Private Function HasPt(b As SldWorks.Body2, p As Variant) As Boolean
    Dim q As Variant: q = b.GetBodyBox()
    HasPt = p(0) * MM >= q(0) - 0.0001 And p(0) * MM <= q(3) + 0.0001 And p(1) * MM >= q(1) - 0.0001 And _
            p(1) * MM <= q(4) + 0.0001 And p(2) * MM >= q(2) - 0.0001 And p(2) * MM <= q(5) + 0.0001
End Function

' End trim: bodies of "trimmed" (mark 1) up to the bodies of "tool" that contain p1 or p2 (mark 2)
Private Sub TrimTo(trimmed As SldWorks.Feature, tool As SldWorks.Feature, p1 As Variant, p2 As Variant, n As Integer)
    Dim sm As SldWorks.SelectionMgr, sd As SldWorks.SelectData, b As Variant, f As SldWorks.Feature
    Set sm = Part.SelectionManager
    Part.ClearSelection2 True
    For Each b In BodiesOf(trimmed)
        Set sd = sm.CreateSelectData: sd.Mark = 1: b.Select2 True, sd
    Next b
    For Each b In BodiesOf(tool)
        Dim hit As Boolean: hit = HasPt(b, p1)
        If Not hit And Not IsEmpty(p2) Then hit = HasPt(b, p2)
        If hit Then
            Set sd = sm.CreateSelectData: sd.Mark = 2: b.Select2 True, sd
        End If
    Next b
    Set f = Part.FeatureManager.InsertWeldmentTrimFeature(swSolidworksWeldmentEndCondOptions_e.swEndConditionTrim)
    If f Is Nothing Then Debug.Print "Trim/Extend" & n & " yaradılmadı - əl ilə edin" Else f.Name = "Trim/Extend" & n: Debug.Print f.Name
End Sub

Private Function L(x1 As Double, y1 As Double, z1 As Double, x2 As Double, y2 As Double, z2 As Double) As Object
    Set L = sk.CreateLine(x1 * MM, y1 * MM, z1 * MM, x2 * MM, y2 * MM, z2 * MM)
End Function

Private Function P0(s As Object) As Object
    Set P0 = s.GetStartPoint2()
End Function

Private Function P1(s As Object) As Object
    Set P1 = s.GetEndPoint2()
End Function

Private Sub Rel(c As String, ParamArray ents() As Variant)
    Dim i As Integer
    Part.ClearSelection2 True
    For i = 0 To UBound(ents)
        If VarType(ents(i)) = vbString Then
            Part.Extension.SelectByID2 "Point1@Origin", "EXTSKETCHPOINT", 0, 0, 0, True, 0, Nothing, 0
        Else
            ents(i).Select4 True, Nothing
        End If
    Next i
    Part.SketchAddConstraints c
    Part.ClearSelection2 True
End Sub

Private Sub SetDim(dd As Object, v As Double)
    If dd Is Nothing Then Debug.Print "ölçü yaradılmadı": Exit Sub
    dd.GetDimension2(0).SetSystemValue3 v * MM, swSetValueInConfiguration_e.swSetValue_InThisConfiguration, Empty
    Part.ClearSelection2 True
End Sub

Private Function StatusName(st As Long) As String
    Select Case st
        Case swConstrainedStatus_e.swFullyConstrained: StatusName = "tam müəyyən"
        Case swConstrainedStatus_e.swUnderConstrained: StatusName = "tam müəyyən deyil"
        Case swConstrainedStatus_e.swOverConstrained: StatusName = "artıq müəyyən"
        Case Else: StatusName = CStr(st)
    End Select
End Function
