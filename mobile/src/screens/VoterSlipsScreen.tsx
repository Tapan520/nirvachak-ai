import React, { useCallback, useEffect, useState } from 'react';
import {
  View, Text, FlatList, StyleSheet, TouchableOpacity,
  ActivityIndicator, RefreshControl, TextInput, Alert,
} from 'react-native';
import { Ionicons } from '@expo/vector-icons';
import * as Print from 'expo-print';
import { getVoterSlips, VoterSlipItem, VoterSlipsPage } from '../api/voterSlips';

const BRAND = '#3b5bdb';

export default function VoterSlipsScreen() {
  const [page,        setPage]        = useState<VoterSlipsPage | null>(null);
  const [currentPage, setCurrentPage] = useState(1);
  const [loading,     setLoading]     = useState(true);
  const [refreshing,  setRefreshing]  = useState(false);
  const [searchInput, setSearchInput] = useState('');
  const [boothInput,  setBoothInput]  = useState('');
  const [searchFilter, setSearchFilter] = useState<string | undefined>(undefined);
  const [boothFilter, setBoothFilter] = useState<number | undefined>(undefined);

  const load = useCallback(async (pg = 1) => {
    try {
      const data = await getVoterSlips(boothFilter, searchFilter, pg);
      setPage(data);
      setCurrentPage(pg);
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, [boothFilter, searchFilter]);

  useEffect(() => { load(1); }, [load]);

  const applyFilters = () => {
    const search = searchInput.trim();
    const n = boothInput.trim() ? parseInt(boothInput, 10) : undefined;
    setSearchFilter(search ? search : undefined);
    setBoothFilter(n);
  };

  const printCurrentPage = async () => {
    try {
      const slips = page?.items ?? [];
      if (slips.length === 0) {
        Alert.alert('No slips', 'There are no voter slips to print on this page.');
        return;
      }

      const html = buildPrintHtml(slips);
      await Print.printAsync({ html });
    } catch {
      Alert.alert('Print failed', 'Unable to open print dialog. Please try again.');
    }
  };

  if (loading) {
    return (
      <View style={s.center}>
        <ActivityIndicator color={BRAND} size="large" />
      </View>
    );
  }

  return (
    <View style={s.container}>
      <View style={s.header}>
        <Text style={s.title}>Voter Slips</Text>
        <Text style={s.sub}>{page?.total ?? 0} total voters</Text>
        <TouchableOpacity style={s.printBtn} onPress={printCurrentPage}>
          <Ionicons name="print-outline" size={14} color="#fff" />
          <Text style={s.printBtnText}>Print</Text>
        </TouchableOpacity>
      </View>

      {/* Search + booth filters */}
      <View style={s.filterRow}>
        <TextInput
          style={s.searchInput}
          value={searchInput}
          onChangeText={setSearchInput}
          placeholder="Search name / EPIC / mobile"
          placeholderTextColor="#adb5bd"
          onSubmitEditing={applyFilters}
          returnKeyType="search"
        />
        <TextInput
          style={s.boothInput}
          value={boothInput}
          onChangeText={setBoothInput}
          placeholder="Booth"
          placeholderTextColor="#adb5bd"
          keyboardType="numeric"
          onSubmitEditing={applyFilters}
          returnKeyType="search"
        />
        <TouchableOpacity style={s.filterBtn} onPress={applyFilters}>
          <Ionicons name="search-outline" size={18} color="#fff" />
        </TouchableOpacity>
        {(boothFilter !== undefined || searchFilter !== undefined) && (
          <TouchableOpacity style={s.clearBtn} onPress={() => { setSearchInput(''); setBoothInput(''); setSearchFilter(undefined); setBoothFilter(undefined); }}>
            <Ionicons name="close-circle" size={20} color="#adb5bd" />
          </TouchableOpacity>
        )}
      </View>

      <FlatList
        data={page?.items ?? []}
        keyExtractor={(v) => v.id.toString()}
        contentContainerStyle={{ padding: 12, paddingBottom: 40 }}
        refreshControl={<RefreshControl refreshing={refreshing} onRefresh={() => { setRefreshing(true); load(1); }} />}
        ListEmptyComponent={
          <View style={s.empty}>
            <Ionicons name="card-outline" size={48} color="#dee2e6" />
            <Text style={s.emptyTxt}>No voter slips found.</Text>
          </View>
        }
        renderItem={({ item: v }) => (
          <View style={s.card}>
            <Text style={s.lineText}>
              <Text style={s.lbl}>Sr:</Text> {v.serialNumber }    
              <Text style={s.lbl}> Ward No:</Text> {v.wardNumber || '- '}    
              <Text style={s.lbl}> Panna:</Text> {v.pannaNumber || '-'}
            </Text>

            <Text style={s.lineText}>
              <Text style={s.lbl}>EPIC:</Text> <Text style={s.voterId}>{v.voterId} </Text>    
              <Text style={s.lbl}> Age:</Text> {v.age > 0 ? v.age : '-'} {v.gender || '-'}
            </Text>

            <Text style={s.lineText}>
              <Text style={s.lbl}>Name:</Text> {v.name}{v.nameLocal ? ` (${v.nameLocal})` : ''}
            </Text>

            <Text style={s.lineText}>
              <Text style={s.lbl}>{getRelationLabel(v.gender, v.age)}:</Text> {v.fatherHusbandName || '-'}
            </Text>

            <Text style={s.lineText}>
              <Text style={s.lbl}>Address:</Text> {v.address || '-'}
            </Text>

            <Text style={s.lineText}>
              <Text style={s.lbl}>Booth Address:</Text> {getBoothAddress(v)}
            </Text>
          </View>
        )}
        ListFooterComponent={
          page && page.totalPages > 1 ? (
            <View style={s.pagination}>
              <TouchableOpacity
                style={[s.pageBtn, currentPage <= 1 && s.pageBtnDisabled]}
                disabled={currentPage <= 1}
                onPress={() => load(currentPage - 1)}>
                <Ionicons name="chevron-back" size={18} color={currentPage <= 1 ? '#dee2e6' : BRAND} />
              </TouchableOpacity>
              <Text style={s.pageTxt}>{currentPage} / {page.totalPages}</Text>
              <TouchableOpacity
                style={[s.pageBtn, currentPage >= page.totalPages && s.pageBtnDisabled]}
                disabled={currentPage >= page.totalPages}
                onPress={() => load(currentPage + 1)}>
                <Ionicons name="chevron-forward" size={18} color={currentPage >= page.totalPages ? '#dee2e6' : BRAND} />
              </TouchableOpacity>
            </View>
          ) : null
        }
      />
    </View>
  );
}

function getRelationLabel(gender?: string, age?: number) {
  if ((gender || '').toUpperCase() === 'F') return (age ?? 0) < 30 ? 'D/O' : 'W/O';
  return 'S/O';
}

function getBoothAddress(v: VoterSlipItem) {
  const suffix = v.boothAddress?.trim() ? ` - ${v.boothAddress.trim()}` : '';
  return `Booth ${v.boothNumber}${suffix}`;
}

function escapeHtml(text?: string | null) {
  return (text ?? '-')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#039;');
}

function buildPrintHtml(items: VoterSlipItem[]) {
  const rows = items.map((v) => {
    const relation = getRelationLabel(v.gender, v.age);
    return `
      <div class="slip">
        <div><strong>Sr:</strong> ${v.serialNumber} &nbsp; <strong>Ward No:</strong> ${escapeHtml(v.wardNumber)} &nbsp; <strong>Panna:</strong> ${escapeHtml(v.pannaNumber)}</div>
        <div><strong>EPIC:</strong> ${escapeHtml(v.voterId)} &nbsp; <strong>Age:</strong> ${v.age > 0 ? v.age : '-'} ${escapeHtml(v.gender)}</div>
        <div><strong>Name:</strong> ${escapeHtml(v.name)}${v.nameLocal ? ` (${escapeHtml(v.nameLocal)})` : ''}</div>
        <div><strong>${relation}:</strong> ${escapeHtml(v.fatherHusbandName)}</div>
        <div><strong>Address:</strong> ${escapeHtml(v.address)}</div>
        <div><strong>Booth Address:</strong> ${escapeHtml(getBoothAddress(v))}</div>
      </div>
    `;
  }).join('');

  return `
    <html>
      <head>
        <meta charset="utf-8" />
        <style>
          body { font-family: Arial, sans-serif; font-size: 11px; margin: 14px; color: #111; }
          .slip { border: 1px solid #222; border-radius: 6px; padding: 8px; margin-bottom: 8px; line-height: 1.4; }
        </style>
      </head>
      <body>
        ${rows}
      </body>
    </html>
  `;
}

const s = StyleSheet.create({
  container:    { flex: 1, backgroundColor: '#f0f2f5' },
  center:       { flex: 1, justifyContent: 'center', alignItems: 'center' },
  header:       { backgroundColor: '#1a1f2e', paddingTop: 52, paddingBottom: 16, paddingHorizontal: 16 },
  title:        { color: '#fff', fontSize: 22, fontWeight: '700' },
  sub:          { color: '#868e96', fontSize: 12, marginTop: 2 },
  printBtn:     { position: 'absolute', right: 16, top: 56, flexDirection: 'row', alignItems: 'center', gap: 6, backgroundColor: BRAND, borderRadius: 16, paddingHorizontal: 10, paddingVertical: 6 },
  printBtnText: { color: '#fff', fontSize: 12, fontWeight: '700' },
  filterRow:    { flexDirection: 'row', alignItems: 'center', margin: 12, gap: 8 },
  searchInput:  { flex: 1, backgroundColor: '#fff', borderRadius: 10, borderWidth: 1, borderColor: '#dee2e6', paddingHorizontal: 14, paddingVertical: 10, fontSize: 14, color: '#212529' },
  boothInput:   { width: 90, backgroundColor: '#fff', borderRadius: 10, borderWidth: 1, borderColor: '#dee2e6', paddingHorizontal: 12, paddingVertical: 10, fontSize: 14, color: '#212529' },
  filterBtn:    { backgroundColor: BRAND, borderRadius: 10, padding: 10 },
  clearBtn:     { padding: 4 },
  card:         { backgroundColor: '#fff', borderRadius: 12, padding: 12, marginBottom: 8, elevation: 1 },
  lineText:     { fontSize: 12, color: '#212529', marginTop: 2, lineHeight: 18 },
  lbl:          { fontWeight: '700', color: '#111827' },
  voterId:      { color: BRAND, fontWeight: '700' },
  pagination:   { flexDirection: 'row', justifyContent: 'center', alignItems: 'center', gap: 20, paddingVertical: 16 },
  pageBtn:      { backgroundColor: '#fff', borderRadius: 8, padding: 8, elevation: 1 },
  pageBtnDisabled: { opacity: 0.4 },
  pageTxt:      { fontSize: 14, fontWeight: '600', color: '#495057' },
  empty:        { alignItems: 'center', paddingVertical: 60 },
  emptyTxt:     { color: '#adb5bd', marginTop: 12, fontSize: 14 },
});
