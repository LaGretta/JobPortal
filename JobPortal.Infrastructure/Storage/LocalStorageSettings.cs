namespace JobPortal.Infrastructure.Storage;

public class LocalStorageSettings
{
    // Порожній — візьмемо App_Data/resumes поруч із застосунком.
    public string RootPath { get; set; } = string.Empty;
}