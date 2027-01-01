<template>
  <div class="border-b border-blueprint-border bg-blueprint-surface overflow-hidden">
    <div class="ticker-wrapper">
      <div v-if="isLoading" class="flex items-center justify-center h-full">
        <span class="font-sans text-xs text-blueprint-text-secondary">Loading rates...</span>
      </div>
      <div v-else-if="tickerRates.length === 0" class="flex items-center justify-center h-full">
        <span class="font-sans text-xs text-blueprint-text-secondary">No rates available</span>
      </div>
      <div v-else class="ticker-content">
        <!-- The list is rendered twice so that the loop has no gap -->
        <template v-for="copy in 2" :key="copy">
          <div
            v-for="rate in tickerRates"
            :key="`${rate.baseCurrency}/${rate.targetCurrency}`"
            class="ticker-item"
            :aria-hidden="copy === 2"
          >
            <span class="font-sans text-xs font-semibold text-blueprint-text">{{ rate.baseCurrency }}/{{ rate.targetCurrency }}</span>
            <span class="font-mono text-xs font-bold ml-2 text-blueprint-text">{{ formatRate(rate.rate) }}</span>
            <span class="font-mono text-xs ml-2" :class="trendTextClass(rate.change24h)">{{ formatChange(rate.change24h) }}</span>
          </div>
        </template>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onUnmounted } from 'vue';
import { getEnrichedRates, type EnrichedExchangeRate } from '@/services/exchangeRateService';
import { formatChange, formatRate, trendTextClass } from '@/utils/formatters';

const tickerRates = ref<EnrichedExchangeRate[]>([]);
const isLoading = ref(true);

let updateInterval: number | null = null;

const fetchRates = async () => {
  try {
    // Use ENRICHED endpoint to get server-side calculated 24h change
    const response = await getEnrichedRates();
    
    if (response?.rates && Array.isArray(response.rates)) {
      tickerRates.value = response.rates.slice(0, 15);
    }
    
    isLoading.value = false;
  } catch (error) {
    console.error('Failed to fetch enriched exchange rates:', error);
    isLoading.value = false;
    // Fallback to empty array on error - graceful degradation
    if (tickerRates.value.length === 0) {
      tickerRates.value = [];
    }
  }
};

onMounted(async () => {
  await fetchRates();
  // Refresh rates every 5 minutes
  updateInterval = window.setInterval(fetchRates, 300000);
});

onUnmounted(() => {
  if (updateInterval) {
    clearInterval(updateInterval);
  }
});
</script>

<style scoped>
.ticker-wrapper {
  position: relative;
  width: 100%;
  overflow: hidden;
  height: 32px;
}

.ticker-content {
  display: flex;
  width: max-content;
  height: 100%;
  animation: ticker 30s linear infinite;
  white-space: nowrap;
}

.ticker-item {
  display: inline-flex;
  align-items: center;
  padding: 0 24px;
  border-right: 1px solid #E2E8F0;
}

@keyframes ticker {
  0% {
    transform: translateX(0);
  }
  100% {
    transform: translateX(-50%);
  }
}

@media (prefers-reduced-motion: reduce) {
  .ticker-wrapper {
    overflow-x: auto;
  }

  .ticker-content {
    animation: none;
  }
}

/* Duplicate content for seamless loop */
.ticker-content::after {
  content: '';
  display: flex;
}
</style>
