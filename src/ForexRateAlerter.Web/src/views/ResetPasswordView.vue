<template>
  <div class="min-h-screen flex items-center justify-center bg-slate-50 py-12 px-4 sm:px-6 lg:px-8">
    <div class="w-full max-w-md bg-white border border-solid border-gray-300 p-6 sm:p-8">
      <template v-if="token">
        <h1 class="text-2xl font-bold text-slate-900 mb-2">Choose a new password</h1>
        <p class="text-gray-600 mb-8">You'll be signed out on all your devices.</p>

        <form class="space-y-6" @submit.prevent="submit">
          <div>
            <div class="flex items-center justify-between mb-2">
              <label for="password" class="text-sm font-medium text-gray-700">New password</label>
              <button
                type="button"
                class="-my-2 py-2 text-sm font-medium text-green-600 hover:text-green-500"
                @click="showPassword = !showPassword"
              >
                {{ showPassword ? 'Hide' : 'Show' }}<span class="sr-only"> password</span>
              </button>
            </div>
            <input
              id="password"
              v-model="password"
              :type="showPassword ? 'text' : 'password'"
              autocomplete="new-password"
              minlength="8"
              class="block w-full px-4 py-3 text-slate-900 placeholder-gray-500 bg-white border border-solid border-gray-300 focus:outline-none focus:border-green-500"
              placeholder="At least 8 characters"
              required
            />
          </div>

          <div v-if="errorMessage" role="alert" class="text-sm text-red-700 bg-red-50 border border-red-200 px-3 py-2">
            {{ errorMessage }}
            <RouterLink to="/forgot-password" class="font-medium underline">Get a new link</RouterLink>
          </div>

          <button
            type="submit"
            :disabled="isLoading"
            class="w-full py-4 px-4 text-base font-semibold text-white bg-green-500 border border-solid border-gray-300 hover:bg-green-600 focus:outline-none focus:bg-green-600 disabled:opacity-50 disabled:cursor-not-allowed"
          >
            {{ isLoading ? 'Saving...' : 'Save new password' }}
          </button>
        </form>
      </template>

      <template v-else>
        <h1 class="text-2xl font-bold text-slate-900 mb-2">This link is incomplete</h1>
        <p class="text-gray-600">
          Open the full link from your email, or
          <RouterLink to="/forgot-password" class="font-medium text-green-600 hover:text-green-500">get a new one</RouterLink>.
        </p>
      </template>

      <p class="mt-8 pt-6 border-t border-solid border-gray-300 text-center text-sm">
        <RouterLink to="/login" class="font-medium text-green-600 hover:text-green-500">Back to sign in</RouterLink>
      </p>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useAuthStore } from '@/stores/auth';
import { resetPassword } from '@/services/authService';
import { apiError } from '@/utils/apiError';

const route = useRoute();
const router = useRouter();
const authStore = useAuthStore();

const token = computed(() => route.hash.slice(1));
const password = ref('');
const showPassword = ref(false);
const isLoading = ref(false);
const errorMessage = ref('');

const submit = async () => {
  if (isLoading.value) return;

  try {
    isLoading.value = true;
    errorMessage.value = '';
    await resetPassword(token.value, password.value);
    // The reset ended this browser's session too, if it had one
    authStore.logout();
    router.replace({ name: 'login', query: { reason: 'reset' } });
  } catch (error) {
    errorMessage.value = apiError(error, 'Could not save your new password. Please try again.');
  } finally {
    isLoading.value = false;
  }
};
</script>
