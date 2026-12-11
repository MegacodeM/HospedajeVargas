import tseslint from 'typescript-eslint'
import globals from 'globals'

export default tseslint.config(
  { ignores: ['dist/**', '.t19-temp/**', 'test-results/**'] },
  { files: ['src/**/*.{ts,tsx}'], extends: [...tseslint.configs.recommended], languageOptions: { globals: globals.browser } },
)
