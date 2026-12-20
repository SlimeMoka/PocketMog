namespace IconArt;

/// <summary>Icono de Pocket Mog: un moogle sonriente con su pompón dentro de una burbuja de bolsillo.</summary>
public static class Icon
{
    public static string Build()
    {
        const string line = "#4e3a2e";
        return $"""
<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512" viewBox="0 0 512 512">
  <defs>
    <radialGradient id="bg" cx="50%" cy="38%" r="70%">
      <stop offset="0%" stop-color="#fff4d6"/>
      <stop offset="65%" stop-color="#f7c9dc"/>
      <stop offset="100%" stop-color="#b79be6"/>
    </radialGradient>
    <radialGradient id="fur" cx="45%" cy="35%" r="70%">
      <stop offset="0%" stop-color="#ffffff"/>
      <stop offset="100%" stop-color="#efe6dc"/>
    </radialGradient>
    <radialGradient id="pom" cx="38%" cy="32%" r="70%">
      <stop offset="0%" stop-color="#ff9aa6"/>
      <stop offset="100%" stop-color="#d8283f"/>
    </radialGradient>
    <linearGradient id="wing" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0%" stop-color="#a77de0"/>
      <stop offset="100%" stop-color="#6c46b4"/>
    </linearGradient>
  </defs>

  <rect x="16" y="16" width="480" height="480" rx="110" fill="url(#bg)" stroke="{line}" stroke-width="10"/>
  <g fill="#ffffff" opacity="0.75">
    <path d="M86,116 l8,20 20,8 -20,8 -8,20 -8,-20 -20,-8 20,-8z"/>
    <path d="M420,150 l6,14 14,6 -14,6 -6,14 -6,-14 -14,-6 14,-6z"/>
    <path d="M400,400 l5,12 12,5 -12,5 -5,12 -5,-12 -12,-5 12,-5z"/>
  </g>

  <!-- Alas -->
  <path d="M196,400 C150,408 104,396 76,352 C98,356 104,340 98,326 C120,336 132,320 128,304 C156,322 186,348 204,378Z" fill="url(#wing)" stroke="{line}" stroke-width="9" stroke-linejoin="round"/>
  <path d="M316,400 C362,408 408,396 436,352 C414,356 408,340 414,326 C392,336 380,320 384,304 C356,322 326,348 308,378Z" fill="url(#wing)" stroke="{line}" stroke-width="9" stroke-linejoin="round"/>

  <!-- Cuerpo y cabeza -->
  <ellipse cx="256" cy="400" rx="92" ry="62" fill="url(#fur)" stroke="{line}" stroke-width="10"/>
  <path d="M180,170 L150,92 L222,140Z" fill="url(#fur)" stroke="{line}" stroke-width="10" stroke-linejoin="round"/>
  <path d="M332,170 L362,92 L290,140Z" fill="url(#fur)" stroke="{line}" stroke-width="10" stroke-linejoin="round"/>
  <path d="M175,150 L162,112 L200,138Z" fill="#f4b6c2"/>
  <path d="M337,150 L350,112 L312,138Z" fill="#f4b6c2"/>
  <ellipse cx="256" cy="262" rx="132" ry="118" fill="url(#fur)" stroke="{line}" stroke-width="10"/>

  <!-- Antena y pompón -->
  <path d="M256,146 C258,110 250,92 256,72" fill="none" stroke="{line}" stroke-width="9" stroke-linecap="round"/>
  <circle cx="256" cy="56" r="34" fill="url(#pom)" stroke="{line}" stroke-width="9"/>
  <ellipse cx="244" cy="44" rx="11" ry="7" fill="#ffffff" opacity="0.7"/>

  <!-- Cara -->
  <path d="M196,252 q16,-20 32,0" fill="none" stroke="{line}" stroke-width="10" stroke-linecap="round"/>
  <path d="M284,252 q16,-20 32,0" fill="none" stroke="{line}" stroke-width="10" stroke-linecap="round"/>
  <ellipse cx="186" cy="292" rx="24" ry="14" fill="#ff9fb4" opacity="0.8"/>
  <ellipse cx="326" cy="292" rx="24" ry="14" fill="#ff9fb4" opacity="0.8"/>
  <ellipse cx="256" cy="286" rx="22" ry="17" fill="#e8334a" stroke="{line}" stroke-width="7"/>
  <ellipse cx="250" cy="281" rx="7" ry="4" fill="#ffffff" opacity="0.7"/>
  <path d="M236,318 q20,18 40,0" fill="none" stroke="{line}" stroke-width="8" stroke-linecap="round"/>

  <!-- Patitas -->
  <ellipse cx="212" cy="456" rx="28" ry="16" fill="url(#fur)" stroke="{line}" stroke-width="8"/>
  <ellipse cx="300" cy="456" rx="28" ry="16" fill="url(#fur)" stroke="{line}" stroke-width="8"/>
</svg>
""";
    }
}
