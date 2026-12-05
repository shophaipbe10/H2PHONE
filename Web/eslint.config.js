import js from '@eslint/js'
import globals from 'globals'
import reactHooks from 'eslint-plugin-react-hooks'
import reactRefresh from 'eslint-plugin-react-refresh'
import tseslint from 'typescript-eslint'
import { defineConfig, globalIgnores } from 'eslint/config'

export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [js.configs.recommended, tseslint.configs.recommended, reactHooks.configs.flat.recommended, reactRefresh.configs.vite],
    languageOptions: {
      globals: globals.browser,
    },
    rules: {
      // JS/TS unused
      'no-unused-vars': 'off',
      '@typescript-eslint/no-unused-vars': 'off',

      // Cho phép any
      '@typescript-eslint/no-explicit-any': 'off',

      // Cho phép require nếu cần
      '@typescript-eslint/no-var-requires': 'off',

      // Cho phép @ts-ignore
      '@typescript-eslint/ban-ts-comment': 'off',

      // Cho phép empty object type {}
      '@typescript-eslint/no-empty-object-type': 'off',

      // Cho phép function rỗng
      '@typescript-eslint/no-empty-function': 'off',

      // Cho phép biến kiểu Function
      '@typescript-eslint/no-unsafe-function-type': 'off',

      // React refresh
      'react-refresh/only-export-components': 'off',
    },
  },
])
