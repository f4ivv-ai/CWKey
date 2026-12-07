# CW Key avec Yaesu FTDX101 / FTDX10 via FT-Control (F4IVV)

Cette copie de CW Key ajoute un type de radio **« Yaesu FTDX101 / FTDX10 (FT-Control, TCI) »**.
Le skimmer décode en même temps tous les signaux CW présents dans l'audio de réception.

## Réglages
1. **FT-Control (Mac)** : menu *Tools › Common Radio Interface* → activer **TCI** (exemple : `192.168.1.16:40001`).
2. **Radio** : mode CW, filtre de réception ouvert au plus large (3 à 4 kHz).
3. **CW Key › Réglages › Radio** :
   - type de radio : *Yaesu FTDX101 / FTDX10 (FT-Control, TCI)* ;
   - adresse et port du TCI de FT-Control ;
   - *Pitch CW du Yaesu* : la même valeur que le menu CW PITCH de la radio (700 Hz par défaut).
4. Activer le skimmer.

## Fonctionnement
- FT-Control envoie l'audio du récepteur (pas de flux IQ). CW Key le transforme en un flux IQ à 48 kHz centré sur 2 000 Hz audio (`src/HfSunSdr.Core/Dsp/AudioToIq.cs`).
- Fréquence de chaque signal : CW-U → fréquence affichée + (tonalité − pitch) ; CW-L → fréquence affichée − (tonalité − pitch).
- Réception seulement : aucune demande d'IQ, rien n'est émis.

## Limite
Seule la fenêtre audio est décodée (environ 3 à 4 kHz), pas toute la bande.
