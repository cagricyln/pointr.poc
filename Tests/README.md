# PagesController Comprehensive Unit Tests

Bu dosya PagesController için kapsamlý birim testlerinin özetini ve yapýsýný içerir. Özellikle Delete metoduna odaklanarak pozitif ve negatif senaryolarý kapsar.

## Test Projesi Kurulumu

Testleri çalýþtýrmak için aþaðýdaki adýmlarý izleyin:

### 1. Proje Yapýsýný Düzelt
```bash
# Ana dizinde çalýþtýrýn
dotnet new sln --name pointr.poc
dotnet sln add pointr.poc.csproj
dotnet sln add Tests/pointr.poc.Tests.csproj

# Test projesi paketlerini yükle
cd Tests
dotnet restore
dotnet build
```

### 2. Test Çalýþtýrma
```bash
# Tüm testleri çalýþtýr
dotnet test

# Specific test kategorisini çalýþtýr
dotnet test --filter "TestCategory=Delete"
dotnet test --filter "TestCategory=Controller"
```

## Test Sýnýflarý ve Kapsam

### 1. PagesControllerTests.cs - Ana Test Sýnýfý
**Kapsam: Tüm controller metodlarý için pozitif/negatif testler**

#### Constructor Tests
- ? Valid parametrelerle nesne oluþturma
- ? Null IPageService ile ArgumentNullException
- ? Null ILogger ile ArgumentNullException

#### GetPages Tests
- ? Valid parametreler ile sayfalama
- ? IncludeArchived flag testi
- ? Invalid page number (0, negatif deðerler)
- ? Invalid page size (0, 101+)
- ? Boundary deðerleri (1, 100)

#### GetPage Tests  
- ? Mevcut sayfa için OK result
- ? Olmayan sayfa için NotFound result
- ? Service çaðrýsý parametrelerinin doðrulanmasý

#### GetPublishedPage Tests
- ? Published sayfa için OK result
- ? Unpublished sayfa için NotFound result
- ? Cache davranýþý (mocked)

#### CreatePage Tests
- ? Valid request ile Created result
- ? Route SiteId'nin request'e atanmasý
- ? Service exception'larýnýn propagation'u
- ? ActionResult routing deðerlerinin kontrolü

#### UpdatePage Tests
- ? Valid update request
- ? NotFoundException propagation
- ? ConcurrencyException propagation
- ? Validation errors

### 2. DeleteAndMaybePublish Tests - ÖZEL ÖNEM ??

#### Pozitif Senaryolar ?
- ? Basit delete (publishDraft=null)
- ? Delete + publish draft (publishDraft=X) 
- ? Idempotent davranýþ (birden fazla çaðrý)
- ? Farklý publishDraft deðerleri (1, 5, 100, int.MaxValue)
- ? Baþarýlý iþlem sonrasý NoContent (204) result
- ? Service metoduna doðru parametrelerin geçirilmesi

#### Negatif Senaryolar ?
- ? Page bulunamadýðýnda NotFoundException
- ? Draft bulunamadýðýnda NotFoundException  
- ? Draft baþka sayfaya ait InvalidOperationException
- ? Concurrency conflict ConcurrencyException
- ? OperationCancelledException
- ? Generic Exception propagation

#### Edge Cases ??
- ?? Empty/whitespace slug deðerleri
- ?? Empty Guid siteId
- ?? Invalid publishDraft deðerleri (0, negatif)
- ?? Null publishDraft vs explicit values
- ?? Concurrent delete requests
- ?? Timeout scenarios

#### Logging Tests ??
- ?? Correct information logging with parameters
- ?? SiteId, slug, publishDraft deðerlerinin loglanmasý
- ?? Null publishDraft logging

### 3. CreatePageDraft Tests
- ? Valid draft creation
- ? Page not found
- ? Invalid content handling
- ? Created result routing

### 4. GetPageDrafts Tests  
- ? Existing page drafts
- ? Empty drafts list
- ? Page not found

### 5. PublishPageDraft Tests
- ? Valid publish request
- ? Page not found
- ? Draft not found
- ? Draft belongs to different page
- ? Invalid draft ID values

## Specialized Test Sýnýflarý

### PagesControllerDeleteSpecializedTests.cs
**Özel olarak Delete metoduna odaklanmýþ detaylý testler**

#### Slug Variations
- Farklý slug formatlarý (unicode, special chars, case sensitivity)
- Slug uzunluk sýnýrlarý
- URL encoding issues

#### Parallel Processing
- Concurrent delete requests
- Race condition tests
- Thread safety verification

#### Performance & Timing
- Timeout handling
- Cancellation token behavior
- Long-running operations

### PagesControllerValidationTests.cs  
**Input validation ve boundary testing**

#### Parameter Validation
- GUID format validation
- String parameter boundaries
- Null/empty parameter handling
- Type conversion edge cases

#### Request Object Validation
- Null request objects
- Invalid request properties
- Model binding scenarios

## Test Data ve Mocking

### Mock Setup Patterns
```csharp
// IPageService mock'u için standard setup
_mockPageService.Setup(x => x.MethodAsync(params))
    .ReturnsAsync(expectedResult);

// Exception scenarios
_mockPageService.Setup(x => x.MethodAsync(params))  
    .ThrowsAsync(new NotFoundException("Entity", "ID"));
```

### Test Data Builders
- PageResponse builders
- PagedResponse builders  
- Exception test data
- Boundary value datasets

### Verification Patterns
```csharp
// Service call verification
_mockPageService.Verify(x => x.Method(expectedParams), Times.Once);

// Logging verification
_mockLogger.Verify(
    x => x.Log(LogLevel.Information, It.IsAny<EventId>(), 
        It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("expectedText")),
        It.IsAny<Exception>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
    Times.Once);
```

## Test Kategorileri ve Attributes

```csharp
[TestCategory("Controller")]
[TestCategory("Delete")]  
[TestCategory("Integration")]
[TestCategory("Performance")]
```

## Coverage Hedefleri

- **Method Coverage:** %100
- **Branch Coverage:** %95+
- **Exception Scenarios:** Tüm exception türleri
- **Edge Cases:** Boundary values ve special inputs
- **Logging:** Tüm log statements

## Çalýþtýrma ve Raporlama

```bash
# Coverage report oluþtur
dotnet test --collect:"XPlat Code Coverage" 
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator "-reports:**/coverage.cobertura.xml" "-targetdir:coveragereport" -reporttypes:Html

# Performance testing
dotnet test --logger trx --results-directory TestResults
```

Bu kapsamlý test paketi PagesController'ýn tüm fonksiyonalitesini, özellikle Delete metodunu, hem pozitif hem negatif senaryolarla test eder ve yüksek kod coverage saðlar.