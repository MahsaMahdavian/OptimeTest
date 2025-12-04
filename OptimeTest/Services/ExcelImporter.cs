using OfficeOpenXml;
using OptimeTest.Models;

namespace OptimeTest.Services;

public class ExcelImporter: IExcelImporter
{
    public ImportedData ImportExcel(string path)
    {
        using var p = new ExcelPackage(new FileInfo(path));
        var sheetData = p.Workbook.Worksheets["Result 1"];
        var sheetCal = p.Workbook.Worksheets["Calibration"] ?? p.Workbook.Worksheets["calibration"];
        
        var raw = new List<RawPoint>();
       
        for (int row = 2; row <= sheetData.Dimension.End.Row; row++)
        {
            var timeCell = sheetData.Cells[row, 1].Value;
            var voltageCell = sheetData.Cells[row, 2].Value;
            if(timeCell == null || voltageCell == null) continue;

            DateTime ts;
            if(timeCell is DateTime dt) ts = dt;
            else if(!DateTime.TryParse(timeCell.ToString(), out ts)) continue;

            if(!double.TryParse(voltageCell.ToString(), out var v)) continue;

            raw.Add(new RawPoint(ts, v));
        }
        
        var cal = new List<CalibrationPoint>();
    
        if(sheetCal != null)
        {
            for (int row = 2; row <= sheetCal.Dimension.End.Row; row++)
            {
                var totalLiterCell = sheetCal.Cells[row, 2].Value;
                var voltCell = sheetCal.Cells[row, 3].Value;
                if(totalLiterCell == null || voltCell == null) continue;
                if(!double.TryParse(totalLiterCell.ToString(), out var lit)) continue;
                if(!double.TryParse(voltCell.ToString(), out var volt)) continue;
                cal.Add(new CalibrationPoint(volt, lit));
            }
        }
        return new ImportedData(raw, cal);
    }
}