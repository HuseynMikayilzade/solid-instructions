' =============================================================================
' Sİ 9, variant 8 (sxem 8): pilləli dairəvi tir - SOLIDWORKS 2021+ VBA makrosu
' F2 = 10 sm2 -> R2 = 17.8 mm (Ø35.6), uzunluq c = 600 (bərkidilən uc)
' F1 = 7 sm2  -> R1 = 14.9 mm (Ø29.8), uzunluqlar b = 300 və a = 400
'
' Müəllimin ardıcıllığı: Sketch1 (Front Plane, çevrə) -> Boss-Extrude1;
' uc üzdə Sketch2 -> Boss-Extrude2 (Merge result söndürülüb); Sketch3 -> Boss-Extrude3.
' Nəticə: Simulation üçün qüvvə nöqtələrində bölünmüş 3 ayrı cisim.
'
' İstifadə: Tools > Macro > New... > .swp saxlayın > mətni yapışdırın > F5.
' Model makronun yanına Part_SI9_v001_SW2021.SLDPRT kimi yazılır.
' Status: eyni API ardıcıllığı C# ilə SOLIDWORKS 2027-də sınaqdan keçib (3 cisim,
' 1 085 455 mm3); VBA modulunun özü bu kompüterdə işlədilməyib.
' =============================================================================
Option Explicit

Private Const MM As Double = 0.001
Private swApp As SldWorks.SldWorks
Private Part As SldWorks.ModelDoc2

Sub main()
    Dim tpl As String, e As Long, w As Long, prevInput As Boolean
    Dim f As SldWorks.Feature, z As Double, i As Integer
    Dim lens As Variant, dias As Variant
    On Error GoTo Fail
    Set swApp = Application.SldWorks
    tpl = swApp.GetUserPreferenceStringValue(swUserPreferenceStringValue_e.swDefaultTemplatePart)
    If Len(tpl) = 0 Or Dir(tpl) = "" Then tpl = swApp.GetDocumentTemplate(swDocumentTypes_e.swDocPART, "", 0, 0, 0)
    Set Part = swApp.NewDocument(tpl, 0, 0, 0)
    Part.Extension.SetUserPreferenceInteger swUserPreferenceIntegerValue_e.swUnitSystem, 0, swUnitSystem_e.swUnitSystem_MMGS
    prevInput = swApp.GetUserPreferenceToggle(swUserPreferenceToggle_e.swInputDimValOnCreate)
    swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, False

    lens = Array(600#, 300#, 400#)          ' c, b, a
    dias = Array(35.6, 29.8, 29.8)          ' D2, D1, D1
    z = 0
    For i = 0 To 2
        Part.ClearSelection2 True
        If i = 0 Then
            Part.Extension.SelectByID2 "Front Plane", "PLANE", 0, 0, 0, False, 0, Nothing, 0
        Else
            If Not SelectEndFace(z) Then Err.Raise vbObjectError + 1, "main", "uc üz tapılmadı (z = " & z & ")"
        End If
        Part.SketchManager.InsertSketch True
        CircleAtOrigin dias(i)
        ' Merge result: yalnız birinci cisim üçün; 2-ci və 3-cü ayrı cisim olur
        Set f = Part.FeatureManager.FeatureExtrusion3(True, False, False, swEndConditions_e.swEndCondBlind, 0, lens(i) * MM, 0, _
                False, False, False, False, 0, 0, False, False, False, False, (i = 0), True, True, 0, 0, False)
        If f Is Nothing Then Err.Raise vbObjectError + 2, "main", "Boss-Extrude" & (i + 1) & " yaradılmadı"
        Debug.Print f.Name & ": L=" & lens(i) & " D=" & dias(i)
        z = z + lens(i)
    Next i

    Dim db As String
    db = Left$(swApp.GetExecutablePath(), InStrRev(swApp.GetExecutablePath(), "\")) & "lang\english\sldmaterials\solidworks materials.sldmat"
    Part.SetMaterialPropertyName2 "", db, "Plain Carbon Steel"
    Part.ForceRebuild3 False
    Debug.Print "cisim sayı: " & (UBound(Part.GetBodies2(swBodyType_e.swSolidBody, True)) + 1)
    Part.ShowNamedView2 "*Isometric", -1: Part.ViewZoomtofit2
    Dim outPath As String
    outPath = swApp.GetCurrentMacroPathFolder() & "\Part_SI9_v001_SW2021.SLDPRT"
    Part.Extension.SaveAs3 outPath, 0, swSaveAsOptions_e.swSaveAsOptions_Silent, Nothing, Nothing, e, w
    swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, prevInput
    MsgBox "Tir hazırdır: " & outPath
    Exit Sub
Fail:
    swApp.SetUserPreferenceToggle swUserPreferenceToggle_e.swInputDimValOnCreate, prevInput
    MsgBox "Xəta: " & Err.Description
End Sub

' çevrə: mərkəzi koordinat başlanğıcında (Coincident), diametr ölçüsü ilə
Private Sub CircleAtOrigin(d As Variant)
    Dim c As SldWorks.SketchSegment, cp As SldWorks.SketchPoint, dd As SldWorks.DisplayDimension
    Set c = Part.SketchManager.CreateCircleByRadius(0, 0, 0, d / 2 * MM)
    Set cp = c.GetCenterPoint2()
    Part.ClearSelection2 True
    cp.Select4 True, Nothing
    Part.Extension.SelectByID2 "Point1@Origin", "EXTSKETCHPOINT", 0, 0, 0, True, 0, Nothing, 0
    Part.SketchAddConstraints "sgCOINCIDENT"
    Part.ClearSelection2 True
    c.Select4 False, Nothing
    Set dd = Part.AddDimension2(d * 0.45 * MM, d * 0.75 * MM, 0)
    If Not dd Is Nothing Then dd.GetDimension2(0).SetSystemValue3 d * MM, swSetValueInConfiguration_e.swSetValue_InThisConfiguration, Empty
    Part.ClearSelection2 True
End Sub

' tirin z məsafəsindəki uc üzünü seçir
Private Function SelectEndFace(z As Double) As Boolean
    Dim b As Variant, fc As Variant, su As SldWorks.Surface, bx As Variant
    For Each b In Part.GetBodies2(swBodyType_e.swSolidBody, False)
        For Each fc In b.GetFaces()
            Set su = fc.GetSurface()
            If su.IsPlane() Then
                bx = fc.GetBox()
                If Abs(bx(2) - z * MM) < 0.000001 And Abs(bx(5) - z * MM) < 0.000001 Then
                    fc.Select4 False, Nothing: SelectEndFace = True: Exit Function
                End If
            End If
        Next fc
    Next b
End Function
