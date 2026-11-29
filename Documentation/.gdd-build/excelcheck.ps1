$ErrorActionPreference='Stop'
$excel=$null
$book=$null
try {
 $excel=New-Object -ComObject Excel.Application
 $excel.Visible=$false
 $excel.DisplayAlerts=$false
 $excel.AutomationSecurity=3
 $book=$excel.Workbooks.Open((Join-Path $PSScriptRoot 'draft.xlsx'),0,$true)
 $sheet=$book.Worksheets.Item('Dashboard')
 $tracker=$book.Worksheets.Item('Content Production')
 $task=$book.Worksheets.Item('Development Backlog')
 $spell=$book.Worksheets.Item('New Spells')
 $index=$book.Worksheets.Item('Pool Index')
 $excel.CalculateFull()
 $initial=[double]$sheet.Range('B9').Value2
 if([math]::Abs($initial-9978.5) -gt .001){ throw "Vollrelease-Ausgangswert: $initial" }
 $before=[double]$tracker.Range('AB5').Value2
 $tracker.Range('I5').Value2='Fertig'
 $excel.Calculate()
 if(([math]::Abs(([double]$tracker.Range('AB5').Value2)-($before-3)) -gt .001) -or ([math]::Abs(([double]$sheet.Range('B9').Value2)-($initial-3)) -gt .001)){throw 'Statusänderung des Produktionsschritts wurde nicht korrekt weitergegeben.'}
 $task.Range('J5').Value2='Fertig'
 $excel.Calculate()
 if([math]::Abs(([double]$sheet.Range('B9').Value2)-($initial-27)) -gt .001){throw 'Systemaufgabe aktualisiert Restbudget nicht.'}
 $key=[string]$spell.Range('A5').Value2
 $cell=$index.Columns.Item(1).Find($key)
 $spell.Range('E5').Value2=[double]44
 $excel.Calculate()
 if(([double]$index.Cells.Item($cell.Row,6).Value2) -ne 44){throw 'Spell-Kostenverknüpfung fehlerhaft.'}
 $lookup=$book.Worksheets.Item('Class Balancing').Range('C68').Value2
 if([math]::Abs(([double]$lookup)-(151/7)) -gt .001){throw 'Klassenmittelwert fehlerhaft.'}
 Write-Output "NATIVE_EXCEL_OK sheets=$($book.Worksheets.Count) charts=$($sheet.ChartObjects().Count) release=$initial after_status=$($sheet.Range('B9').Value2) changed_spell_cost=$($index.Cells.Item($cell.Row,6).Value2)"
} finally {
 if($book){$book.Close($false)}
 if($excel){$excel.Quit()}
}

