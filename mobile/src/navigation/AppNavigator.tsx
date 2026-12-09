import React, { useEffect, useMemo, useState } from 'react';
import { NavigationContainer } from '@react-navigation/native';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { Ionicons } from '@expo/vector-icons';
import { ActivityIndicator, View } from 'react-native';
import { useAuth } from '../context/AuthContext';
import { getAccessApi, AccessResponse } from '../api/auth';
import LoginScreen from '../screens/LoginScreen';
import DashboardScreen from '../screens/DashboardScreen';
import VoterListScreen from '../screens/VoterListScreen';
import VoterDetailScreen from '../screens/VoterDetailScreen';
import ElectionDayScreen from '../screens/ElectionDayScreen';
import BoothsScreen from '../screens/BoothsScreen';
import GrievancesScreen from '../screens/GrievancesScreen';
import AddGrievanceScreen from '../screens/AddGrievanceScreen';
import GrievanceDetailScreen from '../screens/GrievanceDetailScreen';
import VolunteersScreen from '../screens/VolunteersScreen';
import CampaignEventsScreen from '../screens/CampaignEventsScreen';
import AnalyticsScreen from '../screens/AnalyticsScreen';
import SurveysScreen from '../screens/SurveysScreen';
import ExpensesScreen from '../screens/ExpensesScreen';
import MoreScreen from '../screens/MoreScreen';
import AnnouncementsScreen from '../screens/AnnouncementsScreen';
import VoterConsentScreen from '../screens/VoterConsentScreen';
import EditVoterSurveyScreen from '../screens/EditVoterSurveyScreen';
import PredictiveAnalyticsScreen from '../screens/PredictiveAnalyticsScreen';
import PhoneBankingScreen from '../screens/PhoneBankingScreen';
import InfluencersScreen from '../screens/InfluencersScreen';
import CompetitorScreen from '../screens/CompetitorScreen';
import BoothShiftsScreen from '../screens/BoothShiftsScreen';
import BudgetScreen from '../screens/BudgetScreen';
import BroadcastScreen from '../screens/BroadcastScreen';
import FieldReportsScreen from '../screens/FieldReportsScreen';
import PannaPramukhScreen from '../screens/PannaPramukhScreen';
import RapidResponseScreen from '../screens/RapidResponseScreen';
import ReportsScreen from '../screens/ReportsScreen';
import ResultsScreen from '../screens/ResultsScreen';
import TransportScreen from '../screens/TransportScreen';
import VoterSlipsScreen from '../screens/VoterSlipsScreen';
import AdminScreen from '../screens/AdminScreen';
import WinProbabilityScreen from '../screens/WinProbabilityScreen';
import WhatsAppOutreachScreen from '../screens/WhatsAppOutreachScreen';
import VolunteerMapScreen from '../screens/VolunteerMapScreen';
import LeaderboardScreen from '../screens/LeaderboardScreen';
import SwingVotersScreen from '../screens/SwingVotersScreen';
import BoothHeatMapScreen from '../screens/BoothHeatMapScreen';
import ElectionDayChecklistScreen from '../screens/ElectionDayChecklistScreen';
import PreferenceAnalyticsScreen from '../screens/PreferenceAnalyticsScreen';
import SurveyDemographicsScreen from '../screens/SurveyDemographicsScreen';
import CandidatesPartiesScreen from '../screens/CandidatesPartiesScreen';
import WardsScreen from '../screens/WardsScreen';
import RewardsScreen from '../screens/RewardsScreen';
import TwoFactorScreen from '../screens/TwoFactorScreen';

const Stack = createNativeStackNavigator();
const Tab = createBottomTabNavigator();
const BRAND = '#3b5bdb';

const TAB_ICONS: Record<string, string> = {
  Dashboard:    'speedometer-outline',
  Voters:       'people-outline',
  'Voter Slips': 'card-outline',
  'Election Day': 'checkmark-circle-outline',
  Grievances:   'alert-circle-outline',
  More:         'grid-outline',
  Logout:       'log-out-outline',
};

const EmptyScreen = () => null;

function MainTabs({ access }: { access: AccessResponse | null }) {
  const { logout } = useAuth();
  const disabled = new Set((access?.disabledModules ?? []).map(x => x.toLowerCase()));
  const role = access?.role ?? '';
  const isSuperAdmin = access?.isSuperAdmin ?? false;
  const isVoterManager = access?.isVoterManager ?? false;
  const isFieldWorker = role === 'FieldWorker';
  const isBoothAgent = role === 'BoothAgent';

  const hasModule = (key: string) => isSuperAdmin || !disabled.has(key.toLowerCase());

  const showDashboard = !isVoterManager && hasModule('Dashboard');
  const showVoters = hasModule('VoterList');
  const showVoterSlips = hasModule('VoterSlips');
  const showElectionDay = !isVoterManager && hasModule('ElectionDay');
  const showGrievances = !isVoterManager && !isFieldWorker && !isBoothAgent && hasModule('Grievances');
  const showMore = !isVoterManager;
  const showLogout = isVoterManager;

  const tabs = useMemo(() => {
    const items: Array<{ name: string; component: any }> = [];
    if (showDashboard) items.push({ name: 'Dashboard', component: DashboardScreen });
    if (showVoters) items.push({ name: 'Voters', component: VoterListScreen });
    if (showVoterSlips) items.push({ name: 'Voter Slips', component: VoterSlipsScreen });
    if (showElectionDay) items.push({ name: 'Election Day', component: ElectionDayScreen });
    if (showGrievances) items.push({ name: 'Grievances', component: GrievancesScreen });
    if (showMore) items.push({ name: 'More', component: MoreScreen });
    if (showLogout) items.push({ name: 'Logout', component: EmptyScreen });

    // Fallback: if everything is hidden for a role/config, keep at least voter list when allowed.
    if (items.length === 0 && showVoters) items.push({ name: 'Voters', component: VoterListScreen });

    return items;
  }, [showDashboard, showVoters, showVoterSlips, showElectionDay, showGrievances, showMore, showLogout]);

  return (
    <Tab.Navigator
      initialRouteName={tabs[0]?.name ?? 'More'}
      screenOptions={({ route }) => ({
        headerShown: false,
        tabBarActiveTintColor: BRAND,
        tabBarInactiveTintColor: '#adb5bd',
        tabBarStyle: { backgroundColor: '#fff', borderTopColor: '#f1f3f5' },
        tabBarIcon: ({ color, size }) => (
          <Ionicons
            name={(TAB_ICONS[route.name] ?? 'ellipse-outline') as any}
            size={size}
            color={color}
          />
        ),
      })}
    >
      {tabs.map(t => (
        <Tab.Screen
          key={t.name}
          name={t.name}
          component={t.component}
          listeners={t.name === 'Logout' ? {
            tabPress: (e) => {
              e.preventDefault();
              void logout();
            },
          } : undefined}
        />
      ))}
    </Tab.Navigator>
  );
}

export default function AppNavigator() {
  const { user, isLoading } = useAuth();
  const [access, setAccess] = useState<AccessResponse | null>(null);
  const [accessLoading, setAccessLoading] = useState(false);

  useEffect(() => {
    let active = true;

    const loadAccess = async () => {
      if (!user) {
        setAccess(null);
        return;
      }

      setAccessLoading(true);
      try {
        const data = await getAccessApi();
        if (active) setAccess(data);
      } catch {
        if (active) {
          setAccess({
            role: user.role,
            isSuperAdmin: user.role === 'SuperAdmin',
            isVoterManager: user.role === 'VoterManager',
            disabledModules: [],
          });
        }
      } finally {
        if (active) setAccessLoading(false);
      }
    };

    loadAccess();
    return () => { active = false; };
  }, [user]);

  if (isLoading || (user && accessLoading)) {
    return (
      <View style={{ flex: 1, justifyContent: 'center', alignItems: 'center', backgroundColor: '#1a1f2e' }}>
        <ActivityIndicator color={BRAND} size="large" />
      </View>
    );
  }

  return (
    <NavigationContainer>
      <Stack.Navigator screenOptions={{ headerShown: false }}>
        {user ? (
          <>
            <Stack.Screen name="Main">
              {() => <MainTabs access={access} />}
            </Stack.Screen>
            {/* Voter Stack */}
            <Stack.Screen name="VoterDetail" component={VoterDetailScreen}
              options={{ headerShown: true, title: 'Voter Details', headerTintColor: BRAND }} />
            {/* Grievance Stack */}
            <Stack.Screen name="AddGrievance" component={AddGrievanceScreen}
              options={{ headerShown: true, title: 'Add Grievance', headerTintColor: BRAND }} />
            <Stack.Screen name="GrievanceDetail" component={GrievanceDetailScreen}
              options={{ headerShown: true, title: 'Grievance Details', headerTintColor: BRAND }} />
            {/* More ? full screens */}
            <Stack.Screen name="Booths" component={BoothsScreen}
              options={{ headerShown: true, title: 'Booth Management', headerTintColor: BRAND }} />
            <Stack.Screen name="Volunteers" component={VolunteersScreen}
              options={{ headerShown: true, title: 'Volunteers', headerTintColor: BRAND }} />
            <Stack.Screen name="CampaignEvents" component={CampaignEventsScreen}
              options={{ headerShown: true, title: 'Campaign Events', headerTintColor: BRAND }} />
            <Stack.Screen name="Analytics" component={AnalyticsScreen}
              options={{ headerShown: true, title: 'Analytics', headerTintColor: BRAND }} />
            <Stack.Screen name="Surveys" component={SurveysScreen}
              options={{ headerShown: true, title: 'Surveys', headerTintColor: BRAND }} />
            <Stack.Screen name="Expenses" component={ExpensesScreen}
              options={{ headerShown: true, title: 'Expenses', headerTintColor: BRAND }} />
            <Stack.Screen name="Announcements" component={AnnouncementsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="VoterConsent" component={VoterConsentScreen}
              options={{ headerShown: true, title: 'Voter Consent Analytics', headerTintColor: BRAND }} />
            <Stack.Screen name="EditVoterSurvey" component={EditVoterSurveyScreen}
              options={{ headerShown: true, title: 'Edit Survey Profile', headerTintColor: BRAND }} />
            <Stack.Screen name="PredictiveAnalytics" component={PredictiveAnalyticsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="PhoneBanking" component={PhoneBankingScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Influencers" component={InfluencersScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Competitor" component={CompetitorScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="BoothShifts" component={BoothShiftsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Budget" component={BudgetScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Broadcast" component={BroadcastScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="FieldReports" component={FieldReportsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="PannaPramukh" component={PannaPramukhScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="RapidResponse" component={RapidResponseScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Reports" component={ReportsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Results" component={ResultsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Transport" component={TransportScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="VoterSlips" component={VoterSlipsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Admin" component={AdminScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="WinProbability" component={WinProbabilityScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="WhatsAppOutreach" component={WhatsAppOutreachScreen}
              options={{ headerShown: true, title: 'WhatsApp Outreach', headerTintColor: '#25D366' }} />
            <Stack.Screen name="VolunteerMap" component={VolunteerMapScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Leaderboard" component={LeaderboardScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="SwingVoters" component={SwingVotersScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="BoothHeatMap" component={BoothHeatMapScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="ElectionDayChecklist" component={ElectionDayChecklistScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="PreferenceAnalytics" component={PreferenceAnalyticsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="SurveyDemographics" component={SurveyDemographicsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="CandidatesParties" component={CandidatesPartiesScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Wards" component={WardsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="Rewards" component={RewardsScreen}
              options={{ headerShown: false }} />
            <Stack.Screen name="TwoFactor" component={TwoFactorScreen}
              options={{ headerShown: false }} />
          </>
        ) : (
          <Stack.Screen name="Login" component={LoginScreen} />
        )}
      </Stack.Navigator>
    </NavigationContainer>
  );
}
