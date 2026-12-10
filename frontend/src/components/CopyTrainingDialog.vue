<script setup lang="ts">
import Button from 'primevue/button'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Message from 'primevue/message'
import ProgressSpinner from 'primevue/progressspinner'
import Textarea from 'primevue/textarea'
import { computed, ref, useTemplateRef, watch } from 'vue'

import { getErrorMessage } from '../api/httpClient'
import { useGarminActivityDetails } from '../composables/useGarminActivityDetails'
import { buildTrainingReport } from '../utils/trainingReport'

const COPIED_STATE_DURATION_MS = 2000
const FAILED_STATE_DURATION_MS = 6000

const props = defineProps<{
  activityId: number | null
  activityName: string
}>()

const visible = defineModel<boolean>('visible', { required: true })

const reportField = useTemplateRef<{ $el: HTMLTextAreaElement }>('reportField')

const conditions = ref('')
const feelings = ref('')
const copyState = ref<'idle' | 'copied' | 'failed'>('idle')
let resetCopyStateTimer: ReturnType<typeof setTimeout> | undefined

const { data: details, isPending, isError, error, refetch } = useGarminActivityDetails(
  () => props.activityId,
)

const report = computed(() =>
  details.value
    ? buildTrainingReport(details.value, { conditions: conditions.value, feelings: feelings.value })
    : '',
)

const copyButton = computed(() => {
  switch (copyState.value) {
    case 'copied':
      return { label: 'Skopiowano', icon: 'pi pi-check', severity: 'success' }
    case 'failed':
      return { label: 'Zaznaczono — naciśnij Ctrl+C', icon: 'pi pi-info-circle', severity: 'warn' }
    default:
      return { label: 'Kopiuj do czatu', icon: 'pi pi-copy', severity: undefined }
  }
})

watch(
  () => props.activityId,
  () => {
    conditions.value = ''
    feelings.value = ''
    copyState.value = 'idle'
  },
)

function copyBySelection(): boolean {
  const field = reportField.value?.$el

  if (!field) {
    return false
  }

  field.focus()
  field.select()

  return document.execCommand('copy')
}

async function copyReport() {
  clearTimeout(resetCopyStateTimer)

  try {
    await navigator.clipboard.writeText(report.value)
    copyState.value = 'copied'
  } catch {
    copyState.value = copyBySelection() ? 'copied' : 'failed'
  }

  resetCopyStateTimer = setTimeout(() => {
    copyState.value = 'idle'
  }, copyState.value === 'failed' ? FAILED_STATE_DURATION_MS : COPIED_STATE_DURATION_MS)
}
</script>

<template>
  <Dialog
    v-model:visible="visible"
    modal
    :header="activityName || 'Trening'"
    class="w-full max-w-3xl"
    :dismissable-mask="true"
  >
    <div
      v-if="isPending"
      class="flex justify-center p-8"
    >
      <ProgressSpinner aria-label="Pobieranie szczegółów treningu" />
    </div>

    <div
      v-else-if="isError"
      class="flex flex-col gap-4"
    >
      <Message severity="error">
        {{ getErrorMessage(error) }}
      </Message>
      <Button
        label="Spróbuj ponownie"
        icon="pi pi-refresh"
        severity="secondary"
        class="self-start"
        @click="refetch()"
      />
    </div>

    <div
      v-else
      class="flex flex-col gap-4"
    >
      <div class="flex flex-col gap-2">
        <label
          for="training-conditions"
          class="font-semibold"
        >
          Warunki
        </label>
        <InputText
          id="training-conditions"
          v-model="conditions"
          placeholder="Np. 3°C, silny wiatr, mżawka, ślisko"
        />
      </div>

      <div class="flex flex-col gap-2">
        <label
          for="training-feelings"
          class="font-semibold"
        >
          Twoje odczucia
        </label>
        <Textarea
          id="training-feelings"
          v-model="feelings"
          rows="4"
          auto-resize
          placeholder="Np. ciężkie nogi od początku, oddech pod kontrolą, ostatni odcinek na granicy…"
        />
      </div>

      <div class="flex flex-col gap-2">
        <label
          for="training-report"
          class="font-semibold"
        >
          Tekst do wklejenia
        </label>
        <Textarea
          id="training-report"
          ref="reportField"
          :model-value="report"
          rows="14"
          readonly
          class="font-mono text-sm"
        />
      </div>
    </div>

    <template #footer>
      <Button
        label="Zamknij"
        severity="secondary"
        text
        @click="visible = false"
      />
      <Button
        :label="copyButton.label"
        :icon="copyButton.icon"
        :severity="copyButton.severity"
        :disabled="!report"
        @click="copyReport"
      />
    </template>
  </Dialog>
</template>
