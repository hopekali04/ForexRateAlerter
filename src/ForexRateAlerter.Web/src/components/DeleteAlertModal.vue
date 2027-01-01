<template>
  <Teleport to="body">
    <div v-if="alert" class="fixed inset-0 z-50 overflow-y-auto bg-black bg-opacity-50" role="dialog" aria-modal="true" aria-labelledby="delete-alert-title">
      <div class="flex min-h-full items-center justify-center p-4" @click.self="!deleting && emit('close')">
        <div class="w-full max-w-md bg-white border border-gray-300 p-6">
          <h2 id="delete-alert-title" class="text-xl font-bold text-slate-900 mb-2">Delete this alert?</h2>
          <p class="text-sm text-gray-600">You'll stop getting emails for it. This can't be undone.</p>
          <p class="mt-4 p-4 bg-gray-50 border border-gray-200 text-sm text-gray-700">
            <span class="font-mono font-bold text-slate-900">{{ alert.baseCurrency }}/{{ alert.targetCurrency }}</span>
            {{ formatCondition(alert.condition).toLowerCase() }}
            <span class="font-mono">{{ formatRate(alert.targetRate, true) }}</span>
          </p>
          <div class="mt-6 flex gap-3">
            <button
              type="button"
              :disabled="deleting"
              class="flex-1 min-h-[44px] px-4 text-sm font-semibold text-gray-700 bg-white border border-gray-300 hover:bg-gray-50 disabled:opacity-50"
              @click="emit('close')"
            >
              Keep alert
            </button>
            <button
              type="button"
              :disabled="deleting"
              class="flex-1 min-h-[44px] px-4 text-sm font-semibold text-white bg-red-600 border border-red-600 hover:bg-red-700 disabled:opacity-50"
              @click="emit('confirm')"
            >
              {{ deleting ? 'Deleting...' : 'Delete alert' }}
            </button>
          </div>
        </div>
      </div>
    </div>
  </Teleport>
</template>

<script setup lang="ts">
import { formatCondition, formatRate } from '@/utils/formatters';

defineProps<{
  alert: { baseCurrency: string; targetCurrency: string; condition: string | number; targetRate: number } | null;
  deleting?: boolean;
}>();

const emit = defineEmits<{ close: []; confirm: [] }>();
</script>
