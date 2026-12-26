using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace TouchDeck {
internal static class ShortcutCapture {
 internal static bool IsModifier(Keys k) {
   k &= Keys.KeyCode;
   return k==Keys.ControlKey || k==Keys.LControlKey || k==Keys.RControlKey ||
          k==Keys.ShiftKey || k==Keys.LShiftKey || k==Keys.RShiftKey ||
          k==Keys.Menu || k==Keys.LMenu || k==Keys.RMenu ||
          k==Keys.LWin || k==Keys.RWin;
 }
 internal static string Format(Keys data) {
   Keys key=data&Keys.KeyCode;
   if(key==Keys.None||IsModifier(key))return null;
   var parts=new List<string>();
   if((data&Keys.Control)==Keys.Control)parts.Add("Ctrl");
   if((data&Keys.Shift)==Keys.Shift)parts.Add("Shift");
   if((data&Keys.Alt)==Keys.Alt)parts.Add("Alt");
   if(key>=Keys.D0&&key<=Keys.D9)parts.Add(((int)key-(int)Keys.D0).ToString());
   else if(key==Keys.Return)parts.Add("Enter");
   else if(key==Keys.Escape)parts.Add("Esc");
   else if(key==Keys.Snapshot)parts.Add("PrintScreen");
   else parts.Add(key.ToString());
   string result=String.Join("+",parts);
   Input.Parse(result);
   return result;
 }
}
internal sealed class HotkeyGrid:DataGridView {
 internal event Action<string> ShortcutRecorded;
 internal event Action<string> ShortcutFailed;
 internal bool IsCaptureCell(int row,int column) {
   if(row<0||row>=Rows.Count || column<1 || column>2 || Columns.Count<3)return false;
   string a=Convert.ToString(Rows[row].Cells[0].Value);
   return column==1?(a=="Key"||a=="Hold"||a=="ToggleKey"):(a=="ToggleKey"||a=="AppKey");
 }
 internal bool CurrentIsCapture {get{return CurrentCell!=null&&IsCaptureCell(CurrentCell.RowIndex,CurrentCell.ColumnIndex);}}
 internal bool RecordKey(Keys keyData){
   if(!CurrentIsCapture)return false;
   try {
     string value=ShortcutCapture.Format(keyData);
     if(value==null)return true;
     if(IsCurrentCellInEditMode)CancelEdit();
     CurrentCell.Value=value;
     InvalidateCell(CurrentCell);
     if(ShortcutRecorded!=null)ShortcutRecorded(value);
   }catch(Exception e){if(ShortcutFailed!=null)ShortcutFailed(e.Message);}
   return true;
 }
 protected override bool ProcessCmdKey(ref Message msg, Keys keyData) {
   if((msg.Msg==0x100||msg.Msg==0x104)&&RecordKey(keyData))return true;
   return base.ProcessCmdKey(ref msg,keyData);
 }
 protected override bool ProcessDialogKey(Keys keyData){
   if(RecordKey(keyData))return true;
   return base.ProcessDialogKey(keyData);
 }
 protected override bool ProcessDataGridViewKey(KeyEventArgs e){
   if(RecordKey(e.KeyData))return true;
   return base.ProcessDataGridViewKey(e);
 }
 protected override void OnKeyDown(KeyEventArgs e){
   if(RecordKey(e.KeyData)){e.Handled=true;e.SuppressKeyPress=true;return;}
   base.OnKeyDown(e);
 }
 protected override void OnCellBeginEdit(DataGridViewCellCancelEventArgs e){
   if(IsCaptureCell(e.RowIndex,e.ColumnIndex)){e.Cancel=true;}
   base.OnCellBeginEdit(e);
 }
 protected override void OnCellFormatting(DataGridViewCellFormattingEventArgs e){
   base.OnCellFormatting(e);
   if(IsCaptureCell(e.RowIndex,e.ColumnIndex)){
      e.CellStyle.ForeColor=Palette.Accent;e.CellStyle.SelectionForeColor=Color.White;
      e.CellStyle.BackColor=Palette.Parse("#252842");e.CellStyle.SelectionBackColor=Palette.Parse("#514478");
   }
 }
 internal bool SimulateCommand(Keys keys){var m=Message.Create(Handle,0x100,IntPtr.Zero,IntPtr.Zero);return ProcessCmdKey(ref m,keys);}
}
}


