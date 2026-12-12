# Inställningar

Dina inställningar sparas i den här webbläsaren, aldrig i ritningsfiler.

- **Användarnamn** skrivs in i revisionsloggen för de ritningar du sparar.
- **Land** och **Skala** avgör vilka standarder och ändprofiler som erbjuds.
- **API-nyckel för Modulregistret** behövs för att hämta från Modulregistret och för att ladda upp ritningar dit. Utan den visas inte knapparna för det. Modulregistret är frivilligt: allt annat fungerar utan nyckel.

## Så får du en API-nyckel

API-nyckeln kommer från [Modulregistret](https://moduleregistry.azurewebsites.net):

1. Du behöver ett konto i Modulregistret. Om du inte har något, fråga en landsadministratör för registret i ditt land.
2. En landsadministratör måste ge ditt konto API-åtkomst (*Är API-åtkomst tillåten?* på din person i registret).
3. Logga in i Modulregistret och öppna dina *Användarinställningar*. Din *API-nyckel* visas där när du har fått API-åtkomst.
4. Kopiera nyckeln och klistra in den i **API-nyckel för Modulregistret** här, och spara.

Nyckeln är personlig: det du laddar upp görs som du, och registret avgör vad du får göra. <registry>För att ladda upp en ändprofil krävs rätten att hantera ändprofiler, och för att ladda upp en lokalritning rätten att redigera lokalen.</registry>

## Är nyckeln giltig?

När du sparar inställningarna kontrolleras nyckeln med Modulregistret, och sidan visar resultatet. Inget som använder Modulregistret visas förrän nyckeln har visat sig giltig. Kan registret inte nås kontrolleras nyckeln nästa gång du startar appen, eller när du trycker på **Kontrollera nyckeln**.

Modulregistret spärrar den som fortsätter försöka med fel nycklar: två försök spärrar dig i en vecka. En nyckel som inte godtas provas därför inte igen förrän du ber om det.

## Inställningsfil

Exportera dina inställningar till en fil, och importera dem igen om webbläsaren har glömt dem, eller i en annan webbläsare. Om webbläsaren behåller dina data visas på välkomstsidan.
