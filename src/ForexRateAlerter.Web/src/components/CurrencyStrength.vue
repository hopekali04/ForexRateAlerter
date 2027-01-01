<template>
  <div class="bg-blueprint-surface border border-blueprint-border">
    <div class="border-b border-blueprint-border px-4 md:px-6 py-4 flex items-start justify-between gap-3">
      <div>
        <h3 class="font-sans text-sm font-bold text-blueprint-text uppercase tracking-wide">Top movers</h3>
        <p class="font-sans text-xs text-blueprint-text-secondary mt-1">
          The pairs that changed most. Select one for details, or its bell to set an alert.
        </p>
      </div>

      <select
        v-model="selectedTimeframe"
        aria-label="Period"
        class="flex-shrink-0 min-h-[44px] border border-blueprint-border bg-white pl-3 pr-8 text-sm font-semibold text-blueprint-text focus:outline-none focus:border-blueprint-primary"
        :disabled="isLoading"
        @change="fetchTopMovers"
      >
        <option value="24h">24 hours</option>
        <option value="7d">7 days</option>
        <option value="30d">30 days</option>
      </select>
    </div>

    <p v-if="isLoading" class="text-center py-8 font-sans text-xs text-blueprint-text-secondary">Loading market data...</p>
    <p v-else-if="topMovers.length === 0" class="text-center px-4 py-8 font-sans text-xs text-blueprint-text-secondary">
      {{ emptyMessage || 'No market data available' }}
    </p>

    <ul v-else class="divide-y divide-blueprint-border">
      <li v-for="mover in topMovers" :key="mover.pair" class="flex items-center">
        <button
          type="button"
          class="flex-1 min-w-0 text-left pl-4 md:pl-6 pr-2 py-3 hover:bg-blueprint-bg focus:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-blueprint-primary"
          @click="$emit('view-details', mover.pair)"
        >
          <span class="flex items-baseline justify-between gap-3">
            <span class="min-w-0">
              <span class="font-mono text-sm font-bold text-blueprint-text">{{ mover.pair }}</span>
              <span class="font-mono text-xs text-blueprint-text-secondary ml-2">{{ formatRate(mover.latestRate) }}</span>
            </span>
            <span class="font-mono text-sm font-bold whitespace-nowrap" :class="trendTextClass(mover.changePercent)">
              {{ formatChange(mover.changePercent) }}
            </span>
          </span>
          <span class="block mt-2 h-1.5 bg-gray-100" aria-hidden="true">
            <span
              class="block h-full"
              :class="mover.changePercent >= 0 ? 'bg-blueprint-primary' : 'bg-blueprint-error'"
              :style="{ width: `${barWidth(mover.changePercent)}%` }"
            ></span>
          </span>
        </button>
        <button
          type="button"
          :aria-label="`Set an alert for ${mover.pair}`"
          class="w-11 h-11 mr-2 md:mr-4 flex-shrink-0 flex items-center justify-center text-blueprint-text-secondary hover:text-green-700 hover:bg-blueprint-bg"
          @click="$emit('select-pair', mover.pair)"
        >
          <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9"/>
          </svg>
        </button>
      </li>
    </ul>

    <p v-if="!isLoading && topMovers.length > 0" class="border-t border-blueprint-border px-4 md:px-6 py-3 bg-blueprint-bg font-sans text-xs text-blueprint-text-secondary">
      Bars compare each pair with the biggest mover.
    </p>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import { getTopMovers, type TopMover } from '@/services/exchangeRateService';
import { formatChange, formatRate, trendTextClass } from '@/utils/formatters';

defineEmits<{
  'select-pair': [pair: string]
  'view-details': [pair: string]
}>();

const topMovers = ref<TopMover[]>([]);
const isLoading = ref(true);
const selectedTimeframe = ref('24h');
const emptyMessage = ref('');

const biggestMove = computed(() => Math.max(...topMovers.value.map(m => Math.abs(m.changePercent))));
const barWidth = (change: number) => (biggestMove.value ? (Math.abs(change) / biggestMove.value) * 100 : 0);

const fetchTopMovers = async () => {
  isLoading.value = true;
  emptyMessage.value = '';
  try {
    const response = await getTopMovers(selectedTimeframe.value, 5);
    emptyMessage.value = response.message ?? '';
    topMovers.value = response.message ? [] : (response.topMovers ?? []);
  } catch (error) {
    console.error('Failed to fetch top movers:', error);
    emptyMessage.value = 'Failed to load market data. Please try again.';
    topMovers.value = [];
  } finally {
    isLoading.value = false;
  }
};

onMounted(fetchTopMovers);
</script>
