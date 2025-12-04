using OptimeTest.Models;

namespace OptimeTest.Services;

public interface IExcelImporter
{
    ImportedData ImportExcel(string path);
}