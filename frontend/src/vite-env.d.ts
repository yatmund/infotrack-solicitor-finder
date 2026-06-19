/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Base URL of the InfoTrack API, injected by Aspire. Unset during standalone dev. */
  readonly VITE_API_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
