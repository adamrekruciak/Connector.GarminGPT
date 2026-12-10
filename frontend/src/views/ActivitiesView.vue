<script setup lang="ts">
import Button from 'primevue/button'
import Card from 'primevue/card'
import Message from 'primevue/message'
import ProgressSpinner from 'primevue/progressspinner'
import { computed, ref } from 'vue'

import type { GarminActivity } from '../types/GarminActivity'

import { getErrorMessage } from '../api/httpClient'
import CopyTrainingDialog from '../components/CopyTrainingDialog.vue'
import {
  DEFAULT_ACTIVITIES_LIMIT,
  useGarminActivities,
} from '../composables/useGarminActivities'
import {
  formatDate,
  formatDistance,
  formatDuration,
  formatHeartRate,
  formatPace,
} from '../utils/activityFormatters'

const limit = DEFAULT_ACTIVITIES_LIMIT
const start = ref(0)

const {
  data: activities,
  isPending,
  isFetching,
  isError,
  isPlaceholderData,
  error,
  refetch,
} = useGarminActivities(start, limit)

const page = computed(() => Math.floor(start.value / limit) + 1)
const hasPreviousPage = computed(() => start.value > 0)
const hasNextPage = computed(
  () => !isPlaceholderData.value && (activities.value?.length ?? 0) === limit,
)
const errorMessage = computed(() => getErrorMessage(error.value))

function goToPreviousPage() {
  start.value = Math.max(0, start.value - limit)
}

function goToNextPage() {
  start.value += limit
}

const isCopyDialogVisible = ref(false)
const selectedActivity = ref<GarminActivity | null>(null)

function openCopyDialog(activity: GarminActivity) {
  selectedActivity.value = activity
  isCopyDialogVisible.value = true
}
</script>

<template>
  <main class="mx-auto max-w-6xl p-4 md:p-8">
    <header class="mb-8 flex flex-wrap items-center justify-between gap-4">
      <div>
        <h1 class="text-3xl font-bold">
          GarminGPT
        </h1>
        <p class="mt-1 text-muted-color">
          Twoje ostatnie aktywności z Garmin Connect
        </p>
      </div>

      <Button
        label="Odśwież"
        icon="pi pi-refresh"
        :loading="isFetching"
        @click="refetch()"
      />
    </header>

    <div
      v-if="isPending"
      class="flex justify-center p-8"
    >
      <ProgressSpinner aria-label="Ładowanie aktywności" />
    </div>

    <Message
      v-else-if="isError"
      severity="error"
    >
      {{ errorMessage }}
    </Message>

    <Message
      v-else-if="!activities?.length"
      severity="info"
    >
      {{ hasPreviousPage ? 'Brak kolejnych aktywności.' : 'Brak aktywności.' }}
    </Message>

    <ul
      v-else
      class="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-3"
      :aria-busy="isFetching"
    >
      <li
        v-for="activity in activities"
        :key="activity.activityId"
      >
        <Card class="h-full">
          <template #title>
            {{ activity.activityName || 'Aktywność bez nazwy' }}
          </template>

          <template #subtitle>
            <time :datetime="activity.startTimeLocal.replace(' ', 'T')">
              {{ formatDate(activity.startTimeLocal) }}
            </time>
          </template>

          <template #content>
            <dl class="grid grid-cols-2 gap-x-6 gap-y-4">
              <div>
                <dt class="text-sm text-muted-color">
                  Dystans
                </dt>
                <dd class="text-xl font-semibold">
                  {{ formatDistance(activity.distance) }}
                </dd>
              </div>

              <div>
                <dt class="text-sm text-muted-color">
                  Czas
                </dt>
                <dd class="text-xl font-semibold">
                  {{ formatDuration(activity.duration) }}
                </dd>
              </div>

              <div>
                <dt class="text-sm text-muted-color">
                  Tempo
                </dt>
                <dd class="text-xl font-semibold">
                  {{ formatPace(activity.distance, activity.duration) }}
                </dd>
              </div>

              <div>
                <dt class="text-sm text-muted-color">
                  Tętno (śr. / maks.)
                </dt>
                <dd class="text-xl font-semibold">
                  {{ formatHeartRate(activity.averageHR) }} / {{ formatHeartRate(activity.maxHR) }}
                </dd>
              </div>
            </dl>
          </template>

          <template #footer>
            <Button
              label="Kopiuj do czatu"
              icon="pi pi-copy"
              severity="secondary"
              size="small"
              outlined
              @click="openCopyDialog(activity)"
            />
          </template>
        </Card>
      </li>
    </ul>

    <nav
      v-if="!isPending && (hasPreviousPage || hasNextPage)"
      class="mt-8 flex items-center justify-center gap-4"
      aria-label="Stronicowanie aktywności"
    >
      <Button
        icon="pi pi-chevron-left"
        severity="secondary"
        rounded
        aria-label="Poprzednia strona"
        :disabled="!hasPreviousPage || isFetching"
        @click="goToPreviousPage"
      />
      <span aria-live="polite">Strona {{ page }}</span>
      <Button
        icon="pi pi-chevron-right"
        severity="secondary"
        rounded
        aria-label="Następna strona"
        :disabled="!hasNextPage || isFetching"
        @click="goToNextPage"
      />
    </nav>

    <CopyTrainingDialog
      v-model:visible="isCopyDialogVisible"
      :activity-id="selectedActivity?.activityId ?? null"
      :activity-name="selectedActivity?.activityName ?? ''"
    />
  </main>
</template>
