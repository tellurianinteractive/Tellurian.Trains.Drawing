# Settings

Your settings are kept in this browser, never in drawing files.

- **User name** is recorded in the revision log of the drawings you save.
- **Country** and **Scale** decide which standards and end profiles are offered.
- **Module Registry API key** is needed to fetch from the Module Registry and to upload drawings there. Without it, the buttons for it are not shown. The Module Registry is optional: everything else works without a key.

## Getting an API key

The API key comes from the [Module Registry](https://moduleregistry.azurewebsites.net):

1. You need an account in the Module Registry. If you don't have one, ask a country administrator of the Registry in your country.
2. A country administrator must give your account API access (*Is API access permitted?* on your person in the Registry).
3. Sign in to the Module Registry and open your *User settings*. Your *API key* is shown there once you have API access.
4. Copy the key and paste it in **Module Registry API key** here, then save.

The key is personal: what you upload is done as you, and the Registry decides what you may do. <registry>Uploading an end profile needs the right to manage end profiles, and uploading a locality drawing the right to edit the locality.</registry>

## Is the key valid?

When you save the settings, the key is checked with the Module Registry, and the page tells the result. Nothing that uses the Module Registry is shown until the key is found valid. If the Registry can't be reached, the key is checked the next time you start the app, or when you press **Check the key**.

The Module Registry blocks those who keep trying with wrong keys: two attempts block you for a week. A key that isn't accepted is therefore not tried again until you ask for it.

## Settings file

Export your settings to a file, and import them again if the browser has forgotten them or in another browser. Whether the browser keeps your data is shown on the welcome page.
