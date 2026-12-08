import { vueTsConfigs, withVueTs } from '@vue/eslint-config-typescript'
import pluginVue from 'eslint-plugin-vue'
import { globalIgnores } from 'eslint/config'

export default withVueTs(
  globalIgnores(['dist/**']),
  pluginVue.configs['flat/recommended'],
  vueTsConfigs.recommended,
)
