@echo off
powershell -NoProfile -Command "Add-Type -AssemblyName System.Windows.Forms; Add-Type -AssemblyName System.Drawing; $r=[System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea; [System.Windows.Forms.Cursor]::Position=[System.Drawing.Point]::new([int]($r.Left+$r.Width/2),[int]($r.Top+$r.Height/2))"
