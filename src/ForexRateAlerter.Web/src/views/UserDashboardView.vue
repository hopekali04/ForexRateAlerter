<template>
  <div class="min-h-full bg-blueprint-bg">
    <!-- Market Ticker -->
    <MarketTicker />

    <!-- Main Content -->
    <div class="p-4 md:p-8">
      <!-- Header -->
      <div class="mb-6 flex items-center justify-between gap-4">
        <div>
          <h1 class="font-sans text-2xl font-bold text-blueprint-text">Dashboard</h1>
          <p class="font-sans text-xs text-blueprint-text-secondary mt-1">Rates update hourly</p>
        </div>
        <button
          type="button"
          class="flex-shrink-0 min-h-[44px] px-4 bg-green-700 text-white text-sm font-bold hover:bg-blueprint-text transition-colors"
          @click="openAlertModal"
        >
          + New alert
        </button>
      </div>

      <!-- Dashboard Grid -->
      <div class="grid grid-cols-1 lg:grid-cols-4 gap-4 md:gap-6">
        <!-- Currency Strength (Takes 2 column) -->
        <div class="lg:col-span-2">
          <CurrencyStrength 
            @select-pair="handleSelectPair"
            @view-details="handleViewDetails"
          />
        </div>

        <!-- Alerts List (Takes 2 columns) -->
        <div class="lg:col-span-2">
          <div class="bg-blueprint-surface border border-blueprint-border">
            <!-- Header -->
            <div class="border-b border-blueprint-border px-4 md:px-6 py-4 flex justify-between items-center">
              <div>
                <h3 class="font-sans text-sm font-bold text-blueprint-text uppercase tracking-wide">Your alerts</h3>
                <p class="font-sans text-xs text-blueprint-text-secondary mt-1">{{ activeCount }} active, {{ alerts.length - activeCount }} paused</p>
              </div>
              <button 
                @click="loadAlerts"
                class="w-11 h-11 flex items-center justify-center border border-blueprint-border hover:bg-blueprint-text hover:text-white transition-colors"
                aria-label="Refresh alerts"
              >
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M4 4v5h.582m15.356 2A8.001 8.001 0 004.582 9m0 0H9m11 11v-5h-.581m0 0a8.003 8.003 0 01-15.357-2m15.357 2H15"/>
                </svg>
              </button>
            </div>

            <ul v-if="alerts.length > 0" class="divide-y divide-blueprint-border">
              <li v-for="alert in alerts" :key="alert.id" class="flex items-center gap-2 pl-4 md:pl-6 pr-2 md:pr-4 py-3">
                <div class="flex-1 min-w-0" :class="{ 'opacity-60': !alert.isActive }">
                  <p class="text-sm text-blueprint-text">
                    <span class="font-mono font-bold">{{ alert.baseCurrency }}/{{ alert.targetCurrency }}</span>
                    {{ formatCondition(alert.condition).toLowerCase() }}
                    <span class="font-mono font-bold">{{ formatRate(alert.targetRate, true) }}</span>
                  </p>
                  <p class="mt-1 text-xs text-blueprint-text-secondary">
                    <template v-if="currentRate(alert)">Now <span class="font-mono">{{ formatRate(currentRate(alert)) }}</span></template>
                    <template v-if="comparison(alert)">
                      · <span :class="{ 'font-semibold text-green-700': comparison(alert)?.met }">{{ comparison(alert)?.text }}</span>
                    </template>
                  </p>
                </div>
                <span
                  class="flex-shrink-0 px-2 py-1 text-xs font-medium border"
                  :class="alert.isActive ? 'bg-green-50 border-green-200 text-green-700' : 'bg-gray-50 border-gray-300 text-gray-600'"
                >
                  {{ alert.isActive ? 'Active' : 'Paused' }}
                </span>
                <button
                  type="button"
                  :aria-label="`Delete ${alert.baseCurrency}/${alert.targetCurrency} alert`"
                  class="w-11 h-11 flex-shrink-0 flex items-center justify-center text-blueprint-text-secondary hover:bg-red-50 hover:text-red-600 transition-colors"
                  @click="alertToDelete = alert"
                >
                  <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                    <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M19 7l-.867 12.142A2 2 0 0116.138 21H7.862a2 2 0 01-1.995-1.858L5 7m5 4v6m4-6v6m1-10V4a1 1 0 00-1-1h-4a1 1 0 00-1 1v3M4 7h16"/>
                  </svg>
                </button>
              </li>
            </ul>

            <!-- Empty State -->
            <div v-else class="p-8 text-center">
              <div class="w-16 h-16 border border-blueprint-border bg-blueprint-bg mx-auto mb-4 flex items-center justify-center">
                <svg class="w-8 h-8 text-blueprint-text-secondary" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="1.5" d="M12 6v6m0 0v6m0-6h6m-6 0H6"/>
                </svg>
              </div>
              <p class="font-sans text-sm font-bold text-blueprint-text mb-2">No alerts yet</p>
              <p class="font-sans text-xs text-blueprint-text-secondary">Create one and we'll email you when a rate reaches your target.</p>
            </div>
          </div>
        </div>
      </div>

      <!-- Statistics -->
      <dl class="grid grid-cols-3 gap-px mt-4 md:mt-6 bg-blueprint-border border border-blueprint-border">
        <div v-for="stat in stats" :key="stat.label" class="bg-blueprint-surface p-3 md:p-6">
          <dt class="font-sans text-xs font-bold text-blueprint-text-secondary mb-1">{{ stat.label }}</dt>
          <dd class="font-mono text-2xl md:text-3xl font-bold text-blueprint-text">{{ stat.value }}</dd>
        </div>
      </dl>

      <!-- Interactive Forex Chart -->
      <div class="mt-4 md:mt-6">
        <ForexChart />
      </div>
    </div>

    <!-- Alert Form Modal -->
    <AlertForm 
      :is-open="isModalOpen"
      :prefill-pair="selectedPair"
      :is-submitting="isSaving"
      :error-message="saveError"
      @close="closeAlertModal"
      @submit="handleCreateAlert"
    />

    <DeleteAlertModal :alert="alertToDelete" :deleting="isDeleting" @close="alertToDelete = null" @confirm="handleDeleteAlert" />

    <!-- Details Modal -->
    <Teleport to="body">
      <Transition name="modal">
        <div 
          v-if="isDetailsModalOpen"
          class="fixed inset-0 z-50 flex items-center justify-center p-3 sm:p-4 bg-blueprint-text bg-opacity-80"
          @click.self="closeDetailsModal"
        >
          <!-- Modal Container -->
          <div class="bg-white border-2 border-blueprint-border w-full max-w-lg max-h-full overflow-y-auto">
            <!-- Header -->
            <div class="border-b border-blueprint-border pl-4 sm:pl-6 pr-1 sm:pr-3 py-2 flex justify-between items-center bg-white">
              <div>
                <h2 class="font-sans text-lg font-bold text-blueprint-text">
                  {{ selectedDetails ? `${selectedDetails.baseCurrency}/${selectedDetails.targetCurrency}` : 'Rate details' }}
                </h2>
              </div>
              <button 
                @click="closeDetailsModal"
                aria-label="Close"
                class="w-11 h-11 flex items-center justify-center text-blueprint-text hover:text-blueprint-error transition-colors"
              >
                <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M6 18L18 6M6 6l12 12"/>
                </svg>
              </button>
            </div>

            <!-- Content -->
            <div class="p-4 sm:p-6 bg-white" v-if="selectedDetails">
              <div class="flex justify-between items-start gap-3 mb-4 sm:mb-6">
                <div>
                  <div class="text-2xl sm:text-4xl font-mono font-bold text-blueprint-text">{{ formatRate(selectedDetails.rate) }} {{ selectedDetails.targetCurrency }}</div>
                  <div class="text-sm font-sans font-bold text-blueprint-text-secondary mt-1">for 1 {{ selectedDetails.baseCurrency }}</div>
                </div>
                <div class="text-right whitespace-nowrap">
                  <div class="text-lg font-mono font-bold" :class="trendTextClass(selectedDetails.change24h)">{{ formatChange(selectedDetails.change24h) }}</div>
                  <div class="text-xs text-blueprint-text-secondary">in 24 hours</div>
                </div>
              </div>

              <div class="grid grid-cols-2 gap-2 sm:gap-4 mb-4 sm:mb-6">
                <!-- 24h High -->
                <div class="p-3 border border-blueprint-border bg-blueprint-surface">
                  <div class="text-xs font-sans font-bold text-blueprint-text-secondary uppercase mb-1">24h high</div>
                  <div class="font-mono font-bold text-blueprint-text">{{ formatRate(selectedDetails.high24h) }}</div>
                </div>
                <!-- 24h Low -->
                <div class="p-3 border border-blueprint-border bg-blueprint-surface">
                  <div class="text-xs font-sans font-bold text-blueprint-text-secondary uppercase mb-1">24h low</div>
                  <div class="font-mono font-bold text-blueprint-text">{{ formatRate(selectedDetails.low24h) }}</div>
                </div>
                <!-- Open -->
                <div class="p-3 border border-blueprint-border bg-blueprint-surface">
                  <div class="text-xs font-sans font-bold text-blueprint-text-secondary uppercase mb-1">24 hours ago</div>
                  <div class="font-mono font-bold text-blueprint-text">{{ formatRate(selectedDetails.open24h) }}</div>
                </div>
                <!-- Source -->
                <div class="p-3 border border-blueprint-border bg-blueprint-surface">
                  <div class="text-xs font-sans font-bold text-blueprint-text-secondary uppercase mb-1">Source</div>
                  <div class="font-mono font-bold text-blueprint-text truncate">{{ selectedDetails.source || 'Aggregated' }}</div>
                </div>
              </div>

              <!-- Action Button -->
              <button 
                @click="openAlertFromDetails"
                class="w-full py-3 bg-blueprint-text text-white font-sans text-sm font-bold hover:bg-green-700 transition-colors flex items-center justify-center gap-2"
              >
                <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="square" stroke-linejoin="miter" stroke-width="2" d="M15 17h5l-1.405-1.405A2.032 2.032 0 0118 14.158V11a6.002 6.002 0 00-4-5.659V5a2 2 0 10-4 0v.341C7.67 6.165 6 8.388 6 11v3.159c0 .538-.214 1.055-.595 1.436L4 17h5m6 0v1a3 3 0 11-6 0v-1m6 0H9"/>
                </svg>
                Set an alert for this pair
              </button>
            </div>
            
            <!-- Loading State -->
            <div v-else class="p-12 text-center">
              <span class="font-sans text-xs text-blueprint-text-secondary">Loading details...</span>
            </div>
          </div>
        </div>
      </Transition>
    </Teleport>

    <!-- Toast Notification -->
    <Toast 
      :show="toast.show"
      :message="toast.message"
      :type="toast.type"
      @close="toast.show = false"
    />
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, computed } from 'vue';
import { useExchangeStore } from '@/stores/exchange';
import { createAlert, getUserAlerts, deleteAlert } from '@/services/alertService';
import { getEnrichedRates, type EnrichedExchangeRate } from '@/services/exchangeRateService';
import MarketTicker from '@/components/MarketTicker.vue';
import CurrencyStrength from '@/components/CurrencyStrength.vue';
import AlertForm, { type AlertFormData } from '@/components/AlertForm.vue';
import DeleteAlertModal from '@/components/DeleteAlertModal.vue';
import Toast from '@/components/Toast.vue';
import ForexChart from '@/components/ForexChart.vue';
import { compareToTarget, formatChange, formatCondition, formatRate, isToday, trendTextClass } from '@/utils/formatters';
import { apiError } from '@/utils/apiError';

interface Alert {
  id: string | number;
  baseCurrency: string;
  targetCurrency: string;
  condition: string;
  targetRate: number;
  isActive: boolean;
  lastTriggeredAt: string | null;
}

interface ToastState {
  show: boolean;
  message: string;
  type: 'success' | 'error' | 'info';
}

const exchangeStore = useExchangeStore();

const alerts = ref<Alert[]>([]);
const isModalOpen = ref(false);
const isDetailsModalOpen = ref(false);
const selectedDetails = ref<EnrichedExchangeRate | null>(null);
const selectedPair = ref('');
const isSaving = ref(false);
const saveError = ref('');
const alertToDelete = ref<Alert | null>(null);
const isDeleting = ref(false);
const toast = ref<ToastState>({
  show: false,
  message: '',
  type: 'info',
});

const activeCount = computed(() => alerts.value.filter(a => a.isActive).length);
const stats = computed(() => [
  { label: 'Total alerts', value: alerts.value.length },
  { label: 'Active', value: activeCount.value },
  { label: 'Triggered today', value: alerts.value.filter(a => isToday(a.lastTriggeredAt)).length },
]);

const currentRate = (alert: Alert) => exchangeStore.getRate(alert.baseCurrency, alert.targetCurrency)?.rate;
const comparison = (alert: Alert) => compareToTarget(alert.condition, alert.targetRate, currentRate(alert));

onMounted(() => {
  loadAlerts();
  exchangeStore.fetchRates();
});

const showToast = (message: string, type: 'success' | 'error' | 'info' = 'info') => {
  toast.value = { show: true, message, type };
};

const handleSelectPair = (pair: string) => {
  // Normalize pair string to handle "EUR/USD" or "EURUSD"
  const cleanPair = pair.replace('/', '');
  // Format for the form which might expect "EUR/USD" depending on how it's built
  // But AlertForm takes prefill-pair.
  selectedPair.value = pair.includes('/') ? pair : cleanPair.slice(0, 3) + '/' + cleanPair.slice(3);
  saveError.value = '';
  isModalOpen.value = true;
};

const handleViewDetails = async (pair: string) => {
  try {
    // 1. Show loading state or modal immediately
    isDetailsModalOpen.value = true;
    selectedDetails.value = null; // Clear previous

    // 2. Fetch enriched rates (assuming we don't have a reliable single-endpoint yet)
    // Optimization: In a real app, we'd cache this or use the store. 
    // For now, fetching fresh ensures accuracy.
    const response = await getEnrichedRates();
    
    // 3. Find the pair
    const cleanPair = pair.replace('/', '');
    const base = cleanPair.substring(0, 3);
    const target = cleanPair.substring(base.length); // Handle 3-char codes usually
    
    // Attempt to find match
    const found = response.rates.find((r: EnrichedExchangeRate) => 
      (r.baseCurrency === base && r.targetCurrency === target) ||
      (`${r.baseCurrency}/${r.targetCurrency}` === pair)
    );

    if (found) {
      selectedDetails.value = found;
    } else {
      showToast('Details not available for this pair.', 'error');
      closeDetailsModal();
    }
  } catch (error) {
    console.error('Failed to get details:', error);
    showToast('Failed to load rate details.', 'error');
    closeDetailsModal();
  }
};

const closeDetailsModal = () => {
  isDetailsModalOpen.value = false;
  selectedDetails.value = null;
};

const openAlertFromDetails = () => {
  if (selectedDetails.value) {
    const pair = `${selectedDetails.value.baseCurrency}/${selectedDetails.value.targetCurrency}`;
    closeDetailsModal();
    handleSelectPair(pair);
  }
};

const openAlertModal = () => {
  selectedPair.value = '';
  saveError.value = '';
  isModalOpen.value = true;
};

const closeAlertModal = () => {
  isModalOpen.value = false;
  selectedPair.value = '';
};

const handleCreateAlert = async (formData: AlertFormData) => {
  isSaving.value = true;
  saveError.value = '';
  try {
    await createAlert({
      baseCurrency: formData.baseCurrency,
      targetCurrency: formData.targetCurrency,
      condition: Number(formData.condition),
      targetRate: Number(formData.targetRate),
    });

    closeAlertModal();
    showToast(
      `Alert set: ${formData.baseCurrency}/${formData.targetCurrency} ${formatCondition(formData.condition).toLowerCase()} ${formatRate(Number(formData.targetRate), true)}`,
      'success'
    );
    loadAlerts();
  } catch (error) {
    console.error('Failed to create alert:', error);
    saveError.value = apiError(error, 'Could not save the alert. Please try again.');
  } finally {
    isSaving.value = false;
  }
};

const handleDeleteAlert = async () => {
  if (!alertToDelete.value) return;
  isDeleting.value = true;
  try {
    await deleteAlert(Number(alertToDelete.value.id));
    showToast('Alert deleted', 'success');
    loadAlerts();
  } catch (error) {
    console.error('Failed to delete alert:', error);
    showToast(apiError(error, 'Could not delete the alert. Please try again.'), 'error');
  } finally {
    isDeleting.value = false;
    alertToDelete.value = null;
  }
};

const loadAlerts = async () => {
  try {
    const data = await getUserAlerts();
    alerts.value = data.alerts;
  } catch (error) {
    console.error('Failed to load alerts:', error);
    showToast('Failed to load alerts', 'error');
  }
};
</script>
