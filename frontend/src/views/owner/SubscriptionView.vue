<template>
  <div>
    <h4 class="fw-bold mb-4" style="color:#fff;">{{ $t('subscription.title') }}</h4>

    <div v-if="loading" class="text-center py-5">
      <div class="spinner-border text-primary"></div>
    </div>

    <!-- Active subscription card -->
    <div v-else-if="activeSubscription">
      <div class="videx-card p-4 mb-4" style="max-width:600px;">
        <div class="d-flex justify-content-between align-items-start mb-4">
          <div>
            <span class="badge rounded-pill mb-2" style="background:rgba(52,211,153,.15);color:#34d399;">{{ $t('subscription.active') }}</span>
            <h5 class="fw-bold mb-0" style="color:#fff;">{{ activeSubscription.planName }} {{ $t('subscription.plan') }}</h5>
          </div>
          <div class="text-end">
            <div class="display-6 fw-bold" style="color:var(--gold)">
              ${{ activeSubscription.amount }}<small class="fs-6 text-muted fw-normal">{{ $t('subscription.perMonth') }}</small>
            </div>
          </div>
        </div>

        <div class="row g-3 mb-4">
          <div class="col-6">
            <div class="sub-info-box rounded-3 p-3">
              <div class="small text-muted mb-1">{{ $t('subscription.started') }}</div>
              <div class="fw-semibold">{{ formatDate(activeSubscription.startDate) }}</div>
            </div>
          </div>
          <div class="col-6">
            <div class="sub-info-box rounded-3 p-3">
              <div class="small text-muted mb-1">{{ $t('subscription.nextBilling') }}</div>
              <div class="fw-semibold">{{ formatDate(activeSubscription.nextBillingDate) }}</div>
            </div>
          </div>
          <div class="col-6">
            <div class="sub-info-box rounded-3 p-3">
              <div class="small text-muted mb-1">{{ $t('subscription.paymentMethod') }}</div>
              <div class="fw-semibold">
                <i class="bi bi-credit-card me-1"></i>{{ activeSubscription.paymentMethod }}
              </div>
            </div>
          </div>
          <div class="col-6">
            <div class="sub-info-box rounded-3 p-3">
              <div class="small text-muted mb-1">{{ $t('subscription.businessName') }}</div>
              <div class="fw-semibold">{{ activeSubscription.businessName }}</div>
            </div>
          </div>
        </div>

        <hr />
        <div class="d-flex justify-content-between align-items-center">
          <small class="text-muted">{{ $t('subscription.autoRenew') }}</small>
          <button class="btn btn-sm" style="background:rgba(220,53,69,.1);border:1px solid rgba(220,53,69,.2);color:#f87171;" @click="cancelSubscription">
            <i class="bi bi-x-circle me-1"></i>{{ $t('subscription.cancel') }}
          </button>
        </div>
      </div>
    </div>

    <!-- No subscription — choose plan -->
    <div v-else>
      <p class="text-muted mb-4">{{ $t('subscription.noSubscription') }}</p>
      <div class="row g-4 justify-content-start">
        <div class="col-md-6 col-lg-5">
          <div class="sub-plan-card videx-card p-4 h-100">
            <span class="badge rounded-pill mb-3 px-3 py-2 fw-bold" style="background:rgba(240,165,0,.15);color:var(--gold);border:1px solid rgba(240,165,0,.3);">
              {{ $t('subscription.monthlyPlan') }}
            </span>
            <h3 class="fw-bold display-5" style="color:#fff;">$40<small class="fs-5 text-muted fw-normal">{{ $t('subscription.perMonth') }}</small></h3>
            <p class="text-muted small mb-3">{{ $t('subscription.billedMonthly') }}</p>
            <ul class="list-unstyled mb-4">
              <li class="py-1 small" v-for="fKey in featureKeys" :key="fKey">
                <i class="bi bi-check-lg me-2" style="color:var(--gold);"></i>{{ $t(fKey) }}
              </li>
            </ul>

            <button
              class="btn btn-videx-primary w-100 py-2 fw-bold"
              @click="subscribePayPal"
              :disabled="subscribing || !bizId"
            >
              <span v-if="subscribing" class="spinner-border spinner-border-sm me-2"></span>
              <i v-else class="bi bi-paypal me-2"></i>
              {{ subscribing ? $t('subscription.paypalProcessing') : $t('subscription.payWithPayPal') }}
            </button>

            <p v-if="!bizId" class="text-danger small mt-2">
              <RouterLink to="/dashboard/profile">{{ $t('subscription.createProfileFirst') }}</RouterLink>
            </p>
            <p v-if="paymentError" class="text-danger small mt-2">{{ paymentError }}</p>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useBusinessStore } from '@/stores/business'
import { useAuthStore } from '@/stores/auth'
import { subscriptionApi } from '@/api/subscriptions'
import { storeToRefs } from 'pinia'
import { useI18n } from 'vue-i18n'
import dayjs from 'dayjs'

const bizStore = useBusinessStore()
const authStore = useAuthStore()
const { myBusiness } = storeToRefs(bizStore)
const { t } = useI18n()

const activeSubscription = ref(null)
const subscribing = ref(false)
const loading = ref(true)
const bizId = ref(null)
const paymentError = ref('')

const featureKeys = [
  'subscription.features.unlimitedVideos',
  'subscription.features.allLocations',
  'subscription.features.filters',
  'subscription.features.dashboard',
  'subscription.features.clientAccess',
  'subscription.features.support',
]

onMounted(async () => {
  await bizStore.fetchMy()
  if (myBusiness.value) bizId.value = myBusiness.value.id
  await loadSubscription()
  loading.value = false
})

async function loadSubscription() {
  try {
    const { data } = await subscriptionApi.getMy()
    activeSubscription.value = data.find(s => s.status === 0) || null
  } catch {
    activeSubscription.value = null
  }
}

async function subscribePayPal() {
  if (!bizId.value) return
  subscribing.value = true
  paymentError.value = ''
  try {
    const { data } = await subscriptionApi.initiate({
      businessId: bizId.value,
      paymentMethod: 'PayPal',
      paymentToken: null,
      customerEmail: authStore.user?.email ?? null
    })
    window.location.href = data.approvalUrl
  } catch (e) {
    paymentError.value = e.response?.data?.errors?.[0] || t('subscription.failed')
    subscribing.value = false
  }
}

async function cancelSubscription() {
  if (!confirm(t('subscription.confirmCancel'))) return
  try {
    await subscriptionApi.cancel(activeSubscription.value.id)
    activeSubscription.value = null
  } catch {
    alert(t('subscription.cancelFailed'))
  }
}

function formatDate(date) {
  return date ? dayjs(date).format('MMMM D, YYYY') : '—'
}
</script>

<style scoped>
.sub-info-box {
  background: var(--bg3);
  border: 1px solid var(--border);
}
.sub-info-box .small { color: var(--muted); }
.sub-info-box .fw-semibold { color: var(--text); }

.sub-plan-card {
  border: 1px solid rgba(240,165,0,.25) !important;
  background: linear-gradient(135deg, rgba(240,165,0,.05), rgba(124,58,237,.05));
}
</style>
