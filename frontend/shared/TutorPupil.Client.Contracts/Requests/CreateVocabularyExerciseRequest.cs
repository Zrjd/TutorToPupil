namespace TutorPupil.Client.Contracts.Requests;

/// <summary>Запрос на создание словарного упражнения.</summary>
/// <param name="Title">Название упражнения.</param>
/// <param name="Items">Пары «слово — перевод».</param>
/// <param name="SourceLanguage">Код языка оригинала.</param>
/// <param name="TargetLanguage">Код языка перевода.</param>
public record CreateVocabularyExerciseRequest
{
    /// <summary>Название упражнения.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Пары «слово — перевод».</summary>
    public List<CreateVocabularyItemRequest> Items { get; set; } = new();

    /// <summary>Код языка оригинала.</summary>
    public string? SourceLanguage { get; set; }

    /// <summary>Код языка перевода.</summary>
    public string? TargetLanguage { get; set; }
}

/// <summary>Пара «слово — перевод» в запросе на создание словаря.</summary>
public record CreateVocabularyItemRequest
{
    /// <summary>Слово.</summary>
    public string? Word { get; set; }

    /// <summary>Правильные варианты перевода слова.</summary>
    public List<string>? Translations { get; set; }

    /// <summary>Идентификатор загруженной картинки.</summary>
    public int? ImageMediaFileId { get; set; }

    /// <summary>Внешний URL картинки.</summary>
    public string? ExternalImageUrl { get; set; }

    /// <summary>Идентификатор готовой словарной записи.</summary>
    public int? DictionaryEntryId { get; set; }
}